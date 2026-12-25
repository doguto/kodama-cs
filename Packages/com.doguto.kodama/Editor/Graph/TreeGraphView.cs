using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // <Tree> を 1 つ、上から下へのグラフで見せる. GraphView に触るのは、このクラスと GraphNodeView だけにする
    internal sealed class TreeGraphView : GraphView
    {
        const string StylePath = "Packages/com.doguto.kodama/Editor/Graph/TreeGraph.uss";

        XmlTextElement tree;
        readonly List<GraphNodeView> roots = new List<GraphNodeView>();
        readonly Dictionary<GraphNodeView, List<GraphNodeView>> children = new Dictionary<GraphNodeView, List<GraphNodeView>>();
        bool framesAfterArrange;
        bool isArrangeScheduled;

        // SubTree のダブルクリック. 引数は呼び先の id
        public event Action<string> SubTreeOpened;

        // 属性の入力. 引数は要素・属性の名前・値. 値が null なら属性を消す
        public event Action<XmlTextElement, string, string> AttributeChanged;

        public bool IsReadOnly;

        public TreeGraphView()
        {
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath));
            SetupZoom(0.1f, 2);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new RectangleSelector());

            var grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
        }

        // frames なら、全体が入るように表示位置を合わせる. tree が null なら空にする
        public void Show(XmlTextElement newTree, bool frames)
        {
            tree = newTree;
            if (!frames && tree != null && TryUpdate(GetNodes(tree), roots)) return;

            DeleteElements(graphElements.ToList());
            roots.Clear();
            children.Clear();
            if (tree == null) return;

            foreach (var element in GetNodes(tree))
            {
                roots.Add(AddNode(element, ""));
            }
            if (roots.Count == 0) return;

            // 大きさは次のレイアウトまで決まらない. それまで重なって見えないよう隠す
            framesAfterArrange |= frames;
            contentViewContainer.style.visibility = Visibility.Hidden;
        }

        static List<XmlTextElement> GetNodes(XmlTextElement tree) => tree.Children.FindAll(element => element.Name != "Variable");

        // 途中で false になっても、続けて全部を作り直すので問題ない
        bool TryUpdate(List<XmlTextElement> elements, List<GraphNodeView> nodes)
        {
            if (elements.Count != nodes.Count) return false;
            for (var i = 0; i < elements.Count; i++)
            {
                var caption = elements[i].Parent == tree ? "" : GraphNodeView.GetCaption(elements[i].Parent, i);
                if (!nodes[i].TryUpdate(elements[i], caption) || !TryUpdate(elements[i].Children, children[nodes[i]])) return false;
            }
            return true;
        }

        GraphNodeView AddNode(XmlTextElement element, string caption)
        {
            var node = new GraphNodeView(element, caption, (changed, name, value) => AttributeChanged?.Invoke(changed.Element, name, value), () => TreeKeys.Collect(tree));
            if (IsReadOnly) node.SetReadOnly();
            node.RegisterCallback<MouseDownEvent>(mouse => OnMouseDown(mouse, node.Element));
            node.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            AddElement(node);

            var childNodes = new List<GraphNodeView>();
            children.Add(node, childNodes);
            for (var i = 0; i < element.Children.Count; i++)
            {
                var child = AddNode(element.Children[i], GraphNodeView.GetCaption(element, i));
                childNodes.Add(child);

                var edge = node.Output.ConnectTo(child.Input);
                edge.capabilities = 0;
                edge.pickingMode = PickingMode.Ignore;
                AddElement(edge);
            }
            return node;
        }

        void OnMouseDown(MouseDownEvent mouse, XmlTextElement element)
        {
            if (mouse.clickCount != 2 || mouse.button != 0 || element.Name != "SubTree") return;
            var id = element.GetAttribute("id");
            if (id == null) return;
            mouse.StopPropagation();
            SubTreeOpened?.Invoke(id.Value);
        }

        // 打ち込んで大きさが変わったときも並べ直す
        void OnGeometryChanged(GeometryChangedEvent change)
        {
            if (change.oldRect.size == change.newRect.size || isArrangeScheduled) return;
            isArrangeScheduled = true;
            schedule.Execute(TryArrange);
        }

        void TryArrange()
        {
            isArrangeScheduled = false;
            foreach (var node in children.Keys)
            {
                if (float.IsNaN(node.layout.width) || node.layout.width == 0) return;
            }

            var layoutNodes = new Dictionary<GraphNodeView, TreeLayoutNode>();
            foreach (var node in children.Keys)
            {
                layoutNodes.Add(node, new TreeLayoutNode(node.layout.size));
            }
            foreach (var pair in children)
            {
                layoutNodes[pair.Key].Children.AddRange(pair.Value.ConvertAll(child => layoutNodes[child]));
            }
            TreeLayout.Arrange(roots.ConvertAll(root => layoutNodes[root]));
            foreach (var pair in layoutNodes)
            {
                pair.Key.SetPosition(new Rect(pair.Value.Position, pair.Value.Size));
            }

            contentViewContainer.style.visibility = Visibility.Visible;
            if (!framesAfterArrange) return;
            framesAfterArrange = false;

            // 位置がレイアウトに反映されてから
            schedule.Execute(() => FrameAll());
        }
    }
}
