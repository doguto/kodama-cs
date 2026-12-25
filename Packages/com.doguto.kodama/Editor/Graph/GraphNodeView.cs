using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // Kodama.Node と区別する
    using Node = UnityEditor.Experimental.GraphView.Node;

    internal sealed class GraphNodeView : Node
    {
        readonly string caption;
        readonly List<PortField> fields = new List<PortField>();

        // 編集すると、新しい文書の同じ要素に付け替わる
        public XmlTextElement Element { get; private set; }

        public readonly Port Input;

        // 葉なら null
        public readonly Port Output;

        // caption は、親から見たこの子の役割（Switch の case など）. 無ければ空.
        // onChanged は属性の名前と値で呼ぶ. 値が null なら属性を消す
        public GraphNodeView(XmlTextElement element, string caption, Action<GraphNodeView, string, string> onChanged, Func<IEnumerable<string>> getKeys)
        {
            this.caption = caption;
            Element = element;
            capabilities = Capabilities.Selectable | Capabilities.Ascendable;

            var kind = GraphNodeKinds.Get(element.Name);
            AddToClassList("kodama-node");
            AddToClassList("kodama-" + kind.ToString().ToLowerInvariant());

            title = GetTitle(element);
            tooltip = element.Name;

            titleButtonContainer.RemoveFromHierarchy();
            topContainer.RemoveFromHierarchy();

            Input = CreatePort(Direction.Input);
            mainContainer.Insert(0, Input);
            if (caption != "")
            {
                var label = new Label(caption);
                label.AddToClassList("kodama-caption");
                mainContainer.Insert(1, label);
            }

            foreach (var port in GraphPorts.Get(element))
            {
                var field = new PortField(port, element.GetAttribute(port.Name)?.Value, value => onChanged(this, port.Name, value), getKeys);
                fields.Add(field);
                mainContainer.Add(field);
            }

            if (element.Children.Count == 0 && kind != GraphNodeKind.Control && kind != GraphNodeKind.Decorator) return;
            Output = CreatePort(Direction.Output);
            mainContainer.Add(Output);
        }

        // 入力中の欄を残すため、同じ形の要素なら作り直さずに付け替える. 形が違えば false
        public bool TryUpdate(XmlTextElement element, string newCaption)
        {
            if (element.Name != Element.Name || newCaption != caption || GetTitle(element) != title) return false;
            var ports = GraphPorts.Get(element);
            if (ports.Count != fields.Count) return false;
            for (var i = 0; i < ports.Count; i++)
            {
                if (ports[i].Name != fields[i].Port.Name) return false;
            }

            Element = element;
            foreach (var field in fields)
            {
                field.SetText(element.GetAttribute(field.Port.Name)?.Value);
            }
            return true;
        }

        public void SetReadOnly()
        {
            foreach (var field in fields)
            {
                field.SetEnabled(false);
            }
        }

        static string GetTitle(XmlTextElement element) => (element.Name == "SubTree" ? element.GetAttribute("id")?.Value : null) ?? element.Name;

        // parent から見た index 番目の子の役割. 無ければ空
        public static string GetCaption(XmlTextElement parent, int index)
        {
            if (parent.Name == "IfElse") return index == 0 ? "then" : index == 1 ? "else" : "";
            if (!SwitchAnalyzer.IsSwitch(parent.Name)) return "";

            var value = parent.GetAttribute("case_" + (index + 1));
            if (value != null) return value.Value;
            return index == parent.Children.Count - 1 ? "default" : "";
        }

        Port CreatePort(Direction direction)
        {
            var port = InstantiatePort(Orientation.Vertical, direction, direction == Direction.Input ? Port.Capacity.Single : Port.Capacity.Multi, typeof(Node));
            port.portName = "";
            port.pickingMode = PickingMode.Ignore;
            foreach (var part in port.Query().ToList())
            {
                part.pickingMode = PickingMode.Ignore;
            }
            return port;
        }
    }
}
