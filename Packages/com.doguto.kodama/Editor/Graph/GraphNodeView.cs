using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // Kodama.Node と区別する
    using Node = UnityEditor.Experimental.GraphView.Node;

    internal sealed class GraphNodeView : Node
    {
        readonly TreeGraphView graph;
        readonly List<PortField> fields = new List<PortField>();
        readonly TextField caseField;
        readonly string caption;
        string treeError;

        // 編集すると、新しい文書の同じ要素に付け替わる
        public XmlTextElement Element { get; private set; }

        public readonly PortView Input;

        // 子を持てなければ null
        public readonly PortView Output;

        public readonly List<GraphNodeView> ChildNodes = new List<GraphNodeView>();

        // レイアウトの前でも正しい、左上の位置
        public Vector2 Position { get; private set; }

        // 根のノードの置き場所を表す、上辺の中央
        public Vector2 TopCenter => Position + new Vector2(layout.width / 2, 0);

        public GraphNodeView(XmlTextElement element, TreeGraphView graph, IEdgeConnectorListener listener)
        {
            this.graph = graph;
            Element = element;
            capabilities = Capabilities.Selectable | Capabilities.Ascendable | Capabilities.Copiable;
            if (!graph.IsReadOnly) capabilities |= Capabilities.Movable | Capabilities.Deletable;

            var kind = GraphNodeKinds.Get(element.Name);
            AddToClassList("kodama-node");
            AddToClassList("kodama-" + kind.ToString().ToLowerInvariant());

            title = GetTitle(element);
            ShowError();
            titleButtonContainer.RemoveFromHierarchy();
            topContainer.RemoveFromHierarchy();

            Input = new PortView(Direction.Input, listener);
            mainContainer.Insert(0, Input);
            caption = GetCaption(element);
            if (IsCase(element))
            {
                caseField = new TextField { isDelayed = true };
                caseField.AddToClassList("kodama-case");
                caseField.SetValueWithoutNotify(caption);
                caseField.RegisterValueChangedCallback(change => graph.Edit("Edit Case", edit => edit.SetCase(Element, change.newValue)));
                PortField.IsolateKeys(caseField);
                caseField.SetEnabled(!graph.IsReadOnly);
                mainContainer.Insert(1, caseField);
            }
            else if (caption != "")
            {
                var label = new Label(caption);
                label.AddToClassList("kodama-caption");
                mainContainer.Insert(1, label);
            }

            foreach (var port in GraphPorts.Get(element))
            {
                var field = new PortField(
                    port,
                    element.GetAttribute(port.Name)?.Value,
                    value => graph.Edit($"Edit {port.Name}", edit => edit.SetAttribute(Element, port.Name, value)),
                    graph.GetKeys);
                field.SetEnabled(!graph.IsReadOnly);
                fields.Add(field);
                mainContainer.Add(field);
            }
            if (kind == GraphNodeKind.SubTree && !graph.IsReadOnly)
            {
                var button = new Button { text = "+" };
                button.AddToClassList("kodama-add-argument");
                button.clicked += () => graph.OpenArguments(this, button.worldBound);
                mainContainer.Add(button);
            }

            // 未登録のノードは、子を持てるかどうか分からない
            if (element.Children.Count == 0 && (kind == GraphNodeKind.Action || kind == GraphNodeKind.SubTree)) return;
            Output = new PortView(Direction.Output, listener);
            mainContainer.Add(Output);
        }

        // ツリー全体を調べて分かった誤り. attribute が null か、欄のない属性なら、ノードに出す. message が null なら消す
        public void SetTreeError(string attribute, string message)
        {
            var target = fields.Find(field => field.Port.Name == attribute);
            foreach (var field in fields)
            {
                field.SetTreeError(field == target ? message : null);
            }
            treeError = target == null ? message : null;
            ShowError();
        }

        void ShowError()
        {
            var error = GraphNodeErrors.Get(Element) ?? treeError;
            EnableInClassList("kodama-error", error != null);
            tooltip = error ?? Element.Name;
        }

        // 入力中の欄を残すため、同じ形の要素なら作り直さずに付け替える. 形が違えば false
        public bool TryUpdate(XmlTextElement element)
        {
            if (element.Name != Element.Name || GetTitle(element) != title) return false;
            if (IsCase(element) != (caseField != null) || (caseField == null && GetCaption(element) != caption)) return false;
            var ports = GraphPorts.Get(element);
            if (ports.Count != fields.Count) return false;
            for (var i = 0; i < ports.Count; i++)
            {
                if (ports[i].Name != fields[i].Port.Name) return false;
            }

            Element = element;
            ShowError();
            caseField?.SetValueWithoutNotify(GetCaption(element));
            foreach (var field in fields)
            {
                field.SetText(element.GetAttribute(field.Port.Name)?.Value);
            }
            return true;
        }

        // 自動配置で置く
        public void Place(Vector2 position)
        {
            Position = position;
            base.SetPosition(new Rect(position, layout.size));
        }

        // ドラッグ中に GraphView が呼ぶ. 部分木も一緒に動かす
        public override void SetPosition(Rect rect)
        {
            var offset = rect.position - Position;
            Place(rect.position);
            foreach (var child in ChildNodes)
            {
                if (!child.selected) child.SetPosition(new Rect(child.Position + offset, child.layout.size));
            }
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent menu)
        {
            menu.menu.AppendAction("Open in Text Editor", _ => graph.OpenText(this));
            if (!graph.IsReadOnly) menu.menu.AppendAction("Set as Root", _ => graph.SetRoot(this));
        }

        // Play 中の状態. nodes が null なら、実行中のツリーと関係なく見せる. 空なら、最適化で消えている
        public void ShowStatus(IReadOnlyList<RunningNode> nodes)
        {
            var status = nodes == null ? Status.Idle : RunningNode.GetStatus(nodes);
            EnableInClassList("kodama-removed", nodes?.Count == 0);
            EnableInClassList("kodama-running", status == Status.Running);
            EnableInClassList("kodama-success", status == Status.Success);
            EnableInClassList("kodama-failure", status == Status.Failure);
        }

        static string GetTitle(XmlTextElement element) => (element.Name == "SubTree" ? element.GetAttribute("id")?.Value : null) ?? element.Name;

        static bool IsCase(XmlTextElement element)
            => element.Parent != null && SwitchAnalyzer.IsSwitch(element.Parent.Name) && element.Parent.GetAttribute(GetCaseName(element)) != null;

        static string GetCaseName(XmlTextElement element) => "case_" + (element.Parent.Children.IndexOf(element) + 1);

        // 親から見た役割（Switch の case など）. 無ければ空
        static string GetCaption(XmlTextElement element)
        {
            var parent = element.Parent;
            if (parent == null) return "";
            var index = parent.Children.IndexOf(element);
            if (parent.Name == "IfElse") return index == 0 ? "then" : index == 1 ? "else" : "";
            if (!SwitchAnalyzer.IsSwitch(parent.Name)) return "";
            if (IsCase(element)) return parent.GetAttribute(GetCaseName(element)).Value;
            return index == parent.Children.Count - 1 ? "default" : "";
        }
    }
}
