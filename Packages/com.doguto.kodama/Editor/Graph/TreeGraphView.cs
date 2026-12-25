using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // <Tree> を 1 つ、上から下へのグラフで見せ、操作を GraphEdit に直す.
    // GraphView に触るのは、このクラスと GraphNodeView・PortView・NodeSearchProvider だけにする
    internal sealed class TreeGraphView : GraphView, IEdgeConnectorListener
    {
        const string StylePath = "Packages/com.doguto.kodama/Editor/Graph/TreeGraph.uss";
        const float PasteOffset = 40;

        XmlTextDocument document;
        XmlTextElement tree;
        IReadOnlyList<GraphFragment> fragments = Array.Empty<GraphFragment>();

        // ツリーの根と、その後ろに fragments の根が同じ並びで続く
        readonly List<GraphNodeView> roots = new List<GraphNodeView>();
        // 前順
        readonly List<GraphNodeView> allNodes = new List<GraphNodeView>();
        bool framesAfterArrange;
        bool isArrangeScheduled;
        Vector2 mousePosition;

        // SubTree のダブルクリック. 引数は呼び先の id と、ツリーの中で前から何番目のノードか. つながっていなければ -1
        public event Action<string, int> SubTreeOpened;

        // 引数は、定義ファイルのテキスト上の位置
        public event Action<int> TextOpened;

        // 操作. 引数は Undo に出す名前と、することの中身
        public event Action<string, Action<GraphEdit>> Edited;

        // 足せるノード
        public Func<List<NodeTemplate>> GetTemplates = () => new List<NodeTemplate>();

        // id のツリーが使うキー. SubTree の引数の候補
        public Func<string, IEnumerable<string>> GetTreeKeys = _ => Array.Empty<string>();

        public bool IsReadOnly;

        public TreeGraphView()
        {
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath));
            SetupZoom(0.1f, 2);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            var grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();

            graphViewChanged = OnGraphViewChanged;
            deleteSelection = (_, _) => DeleteSelected();
            serializeGraphElements = elements => string.Join("\n", GraphEdit.GetTopmost(elements.OfType<GraphNodeView>().Select(node => node.Element)).ConvertAll(GetText));
            canPasteSerializedData = data => !IsReadOnly && GraphEdit.TryReadElements(data, out _);
            unserializeAndPaste = (operation, data) =>
            {
                if (operation == "Duplicate") DuplicateSelected();
                else Paste(data);
            };
            nodeCreationRequest = request => OpenSearch(request.screenMousePosition, null, ToContent(mousePosition));

            RegisterCallback<MouseMoveEvent>(mouse => mousePosition = mouse.mousePosition, TrickleDown.TrickleDown);
            RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            RegisterCallback<DragPerformEvent>(OnDragPerform);
        }

        public void Edit(string name, Action<GraphEdit> edit) => Edited?.Invoke(name, edit);

        // ドラッグの処理の途中でノードを作り直すと、マウスが捕まったままになる
        void EditAfterDrag(string name, Action<GraphEdit> edit) => schedule.Execute(() => Edit(name, edit));

        // frames なら、全体が入るように表示位置を合わせる. newTree が null なら空にする
        public void Show(XmlTextDocument newDocument, XmlTextElement newTree, IReadOnlyList<GraphFragment> newFragments, bool frames)
        {
            document = newDocument;
            tree = newTree;
            fragments = newFragments;
            var elements = tree == null ? new List<XmlTextElement>() : tree.Children.FindAll(element => element.Name != "Variable");
            elements.AddRange(fragments.Select(fragment => fragment.Document.Root));
            if (!frames && TryUpdate(elements, roots))
            {
                ScheduleArrange();
                return;
            }

            DeleteElements(graphElements.ToList());
            roots.Clear();
            allNodes.Clear();
            foreach (var element in elements)
            {
                roots.Add(AddNode(element));
            }
            if (roots.Count == 0) return;

            // 大きさは次のレイアウトまで決まらない. それまで重なって見えないよう隠す
            framesAfterArrange |= frames;
            contentViewContainer.style.visibility = Visibility.Hidden;
        }

        public void SelectAndFrame(XmlTextElement element)
        {
            var node = allNodes.Find(item => item.Element == element);
            if (node == null) return;
            ClearSelection();
            AddToSelection(node);

            // 並べる前なら、並べたあとに全体を見せる
            if (contentViewContainer.style.visibility == Visibility.Visible) FrameSelection();
        }

        public void OpenText(GraphNodeView node)
        {
            if (IsInTree(node)) TextOpened?.Invoke(node.Element.Start);
        }

        // nodes は、ツリーの中のノードを前順で. null なら状態を出さない
        public void ShowStatuses(List<IReadOnlyList<RunningNode>> nodes)
        {
            for (var i = 0; i < allNodes.Count; i++)
            {
                allNodes[i].ShowStatus(nodes != null && i < nodes.Count ? nodes[i] : null);
            }
        }

        bool IsInTree(GraphNodeView node) => GraphEdit.IsInside(node.Element, tree);

        // element が null なら、出している誤りを消す
        public void ShowError(XmlTextElement element, string attribute, string message)
        {
            foreach (var node in allNodes)
            {
                node.SetTreeError(attribute, node.Element == element ? message : null);
            }
        }

        // 表示しているノードが使うキー
        public IEnumerable<string> GetKeys()
        {
            var keys = TreeKeys.Collect(tree);
            foreach (var fragment in fragments)
            {
                keys.UnionWith(TreeKeys.Collect(fragment.Document.Root));
            }
            return keys;
        }

        public void SetRoot(GraphNodeView node)
        {
            var old = roots[0].TopCenter;
            Edit("Set Root", edit => edit.SetRoot(node.Element, old));
        }

        // SubTree にまだ書いていない引数を選んで足す
        public void OpenArguments(GraphNodeView node, Rect button)
        {
            var menu = new GenericMenu();
            foreach (var key in GetTreeKeys(node.Element.GetAttribute("id")?.Value))
            {
                if (node.Element.GetAttribute(key) == null) menu.AddItem(new GUIContent(key), false, () => Edit($"Add {key}", edit => edit.SetAttribute(node.Element, key, "{" + key + "}")));
            }
            if (node.Element.GetAttribute("_autoremap") == null)
            {
                menu.AddItem(new GUIContent("_autoremap"), false, () => Edit("Add _autoremap", edit => edit.SetAttribute(node.Element, "_autoremap", "true")));
            }
            menu.DropDown(button);
        }

        public override List<Port> GetCompatiblePorts(Port start, NodeAdapter adapter) => ports.ToList().FindAll(port =>
        {
            if (port.direction == start.direction || port.node == start.node) return false;
            var (parent, child) = start.direction == Direction.Output ? (start.node, port.node) : (port.node, start.node);
            return !GraphEdit.IsInside(((GraphNodeView)parent).Element, ((GraphNodeView)child).Element);
        });

        public void OnDrop(GraphView graphView, Edge edge)
        {
            var parent = (GraphNodeView)edge.output.node;
            var child = (GraphNodeView)edge.input.node;
            var index = GetIndex(parent, child.TopCenter.x, child);
            var detached = GetDetachedPosition(parent);
            EditAfterDrag("Connect", edit => edit.Connect(child.Element, parent.Element, index, detached));
        }

        // 空いた場所まで引いたら、足すノードを選ぶ
        public void OnDropOutsidePort(Edge edge, Vector2 position)
        {
            var from = (GraphNodeView)(edge.output ?? edge.input).node;
            var screenPosition = GUIUtility.GUIToScreenPoint(position);
            if (edge.output != null) OpenSearch(screenPosition, from, ToContent(position));
            else
            {
                var templates = GetTemplates().FindAll(template => template.CanHaveChildren);
                NodeSearchProvider.Open(screenPosition, templates, template => Edit($"Add {template.Name}", edit => edit.Wrap(from.Element, template.Text)));
            }
        }

        // parent が null なら、つながっていないノードにする
        void OpenSearch(Vector2 screenPosition, GraphNodeView parent, Vector2 position)
        {
            if (!IsReadOnly && tree != null) NodeSearchProvider.Open(screenPosition, GetTemplates(), template => AddNew(template, parent, position));
        }

        void AddNew(NodeTemplate template, GraphNodeView parent, Vector2 position)
        {
            if (parent == null)
            {
                Edit($"Add {template.Name}", edit => edit.Add(template.Text, position));
                return;
            }
            var index = GetIndex(parent, position.x, null);
            var detached = GetDetachedPosition(parent);
            Edit($"Add {template.Name}", edit => edit.Add(template.Text, parent.Element, index, detached));
        }

        // x に置いたときの、兄弟の中の順番. excluded は数えない
        static int GetIndex(GraphNodeView parent, float x, GraphNodeView excluded) => parent.ChildNodes.Count(child => child != excluded && child.TopCenter.x < x);

        // 押し出される子の置き場所. 重なりは配置のときに直す
        static Vector2 GetDetachedPosition(GraphNodeView parent) => parent.ChildNodes.Count == 0 ? default : parent.ChildNodes[0].TopCenter;

        bool TryUpdate(List<XmlTextElement> elements, List<GraphNodeView> nodes)
        {
            // 途中で false になっても、続けて全部を作り直すので問題ない
            if (elements.Count != nodes.Count) return false;
            for (var i = 0; i < elements.Count; i++)
            {
                if (!nodes[i].TryUpdate(elements[i]) || !TryUpdate(elements[i].Children, nodes[i].ChildNodes)) return false;
            }
            return true;
        }

        GraphNodeView AddNode(XmlTextElement element)
        {
            var node = new GraphNodeView(element, this, IsReadOnly ? null : this);
            node.RegisterCallback<MouseDownEvent>(mouse => OnMouseDown(mouse, node));
            node.RegisterCallback<GeometryChangedEvent>(change =>
            {
                // 打ち込んで大きさが変わったときも並べ直す. 動かしただけでも、画素への丸めで 1 未満は変わる
                var difference = change.newRect.size - change.oldRect.size;
                if (!(Math.Abs(difference.x) < 1 && Math.Abs(difference.y) < 1)) ScheduleArrange();
            });
            AddElement(node);
            allNodes.Add(node);

            foreach (var childElement in element.Children)
            {
                var child = AddNode(childElement);
                node.ChildNodes.Add(child);

                var edge = node.Output.ConnectTo(child.Input);
                edge.capabilities = IsReadOnly ? 0 : Capabilities.Selectable | Capabilities.Deletable;
                AddElement(edge);
            }
            return node;
        }

        void OnMouseDown(MouseDownEvent mouse, GraphNodeView node)
        {
            var element = node.Element;
            if (mouse.clickCount != 2 || mouse.button != 0 || element.Name != "SubTree") return;
            var id = element.GetAttribute("id");
            if (id == null) return;
            mouse.StopPropagation();
            SubTreeOpened?.Invoke(id.Value, IsInTree(node) ? allNodes.IndexOf(node) : -1);
        }

        void DeleteSelected()
        {
            if (IsReadOnly) return;
            var nodes = selection.OfType<GraphNodeView>().Select(node => node.Element).ToList();
            var cut = selection.OfType<Edge>().Select(edge => (GraphNodeView)edge.input.node).Select(node => (node.Element, node.TopCenter)).ToList();
            if (nodes.Count != 0 || cut.Count != 0) Edit("Delete", edit => edit.Delete(nodes, cut));
        }

        void DuplicateSelected()
        {
            var nodes = selection.OfType<GraphNodeView>().ToList();
            if (nodes.Count != 0) Edit("Duplicate", edit => edit.Duplicate(nodes.ConvertAll(node => node.Element), nodes.ConvertAll(node => node.TopCenter)));
        }

        void Paste(string data)
        {
            if (tree == null || !GraphEdit.TryReadElements(data, out var elements)) return;
            var position = ToContent(mousePosition);
            Edit("Paste", edit =>
            {
                for (var i = 0; i < elements.Count; i++)
                {
                    edit.Add(elements[i], position + new Vector2(PasteOffset * i, 0));
                }
            });
        }

        string GetText(XmlTextElement element)
        {
            var fragment = fragments.FirstOrDefault(item => GraphEdit.IsInside(element, item.Document.Root));
            return (fragment == null ? document : fragment.Document).GetFragment(element);
        }

        // ドラッグの終わり. つながっていない部分木は動かし、ほかは兄弟の中で並べ替える
        GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (change.movedElements == null) return change;
            var moved = change.movedElements.OfType<GraphNodeView>().ToList();
            moved.RemoveAll(node => moved.Exists(other => other != node && GraphEdit.IsInside(node.Element, other.Element)));

            // 並べ替えると要素が古くなるので、1 回の操作で扱う親は 1 つにする
            var reordered = moved.FirstOrDefault(node => node.Element.Parent != null && node.Element.Parent.Name != "Tree");
            var positions = moved.FindAll(node => node.Element.Parent == null).ConvertAll(node => (Fragment: fragments[roots.IndexOf(node) - (roots.Count - fragments.Count)], node.TopCenter));
            var order = reordered == null ? new List<(XmlTextElement, int)>() : GetNewOrder(reordered, moved);
            if (positions.Count != 0 || order.Count != 0)
            {
                EditAfterDrag("Move", edit =>
                {
                    foreach (var (fragment, position) in positions)
                    {
                        fragment.Position = position;
                    }
                    if (order.Count != 0) edit.Reorder(order);
                });
            }

            // 順番が変わらなければ、元の場所に戻す
            ScheduleArrange();
            return change;
        }

        // 順番が変わらなければ空
        List<(XmlTextElement, int)> GetNewOrder(GraphNodeView node, List<GraphNodeView> moved)
        {
            var siblings = allNodes.Find(parent => parent.ChildNodes.Contains(node)).ChildNodes;
            var sorted = siblings.OrderBy(sibling => sibling.TopCenter.x).ToList();
            var order = new List<(XmlTextElement, int)>();
            if (sorted.SequenceEqual(siblings)) return order;
            for (var i = 0; i < sorted.Count; i++)
            {
                if (moved.Contains(sorted[i])) order.Add((sorted[i].Element, i));
            }
            return order;
        }

        void OnDragUpdated(DragUpdatedEvent drag)
        {
            if (!(DragAndDrop.GetGenericData(NodePalette.DragKey) is NodeTemplate) || IsReadOnly || tree == null) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            drag.StopPropagation();
        }

        // 子を持てるノードの上に落としたら、その子にする
        void OnDragPerform(DragPerformEvent drag)
        {
            if (!(DragAndDrop.GetGenericData(NodePalette.DragKey) is NodeTemplate template) || IsReadOnly || tree == null) return;
            DragAndDrop.AcceptDrag();
            drag.StopPropagation();
            var target = drag.target as VisualElement;
            var node = target as GraphNodeView ?? target?.GetFirstAncestorOfType<GraphNodeView>();
            AddNew(template, node?.Output == null ? null : node, ToContent(drag.mousePosition));
        }

        Vector2 ToContent(Vector2 worldPosition) => contentViewContainer.WorldToLocal(worldPosition);

        void ScheduleArrange()
        {
            if (isArrangeScheduled) return;
            isArrangeScheduled = true;
            schedule.Execute(TryArrange);
        }

        void TryArrange()
        {
            isArrangeScheduled = false;
            if (allNodes.Exists(node => float.IsNaN(node.layout.width) || node.layout.width == 0)) return;

            var layoutNodes = allNodes.ToDictionary(node => node, node => new TreeLayoutNode(node.layout.size));
            foreach (var pair in layoutNodes)
            {
                pair.Value.Children.AddRange(pair.Key.ChildNodes.ConvertAll(child => layoutNodes[child]));
            }

            var rootCount = roots.Count - fragments.Count;
            var placed = new List<TreeLayoutNode>();
            var treeRoots = roots.GetRange(0, rootCount).ConvertAll(root => layoutNodes[root]);
            TreeLayout.Arrange(treeRoots);
            treeRoots.ForEach(root => Collect(root, placed));
            for (var i = 0; i < fragments.Count; i++)
            {
                var root = layoutNodes[roots[rootCount + i]];
                TreeLayout.Arrange(new[] { root });
                var nodes = new List<TreeLayoutNode>();
                Collect(root, nodes);
                nodes.ForEach(node => node.Position += fragments[i].Position);
                TreeLayout.AvoidOverlap(nodes, placed);
                placed.AddRange(nodes);
            }
            foreach (var pair in layoutNodes)
            {
                pair.Key.Place(pair.Value.Position);
            }

            contentViewContainer.style.visibility = Visibility.Visible;
            if (!framesAfterArrange) return;
            framesAfterArrange = false;

            // 位置がレイアウトに反映されてから
            schedule.Execute(() => FrameAll());
        }

        static void Collect(TreeLayoutNode node, List<TreeLayoutNode> nodes)
        {
            nodes.Add(node);
            node.Children.ForEach(child => Collect(child, nodes));
        }
    }
}
