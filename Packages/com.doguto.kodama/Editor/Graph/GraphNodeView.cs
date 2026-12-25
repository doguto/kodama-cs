using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // Kodama.Node と区別する
    using Node = UnityEditor.Experimental.GraphView.Node;

    internal sealed class GraphNodeView : Node
    {
        public readonly XmlTextElement Element;
        public readonly Port Input;

        // 葉なら null
        public readonly Port Output;

        // caption は、親から見たこの子の役割（Switch の case など）. 無ければ空
        public GraphNodeView(XmlTextElement element, string caption)
        {
            Element = element;
            capabilities = Capabilities.Selectable | Capabilities.Ascendable;

            var kind = GraphNodeKinds.Get(element.Name);
            AddToClassList("kodama-node");
            AddToClassList("kodama-" + kind.ToString().ToLowerInvariant());

            var id = element.GetAttribute("id")?.Value;
            var isSubTree = kind == GraphNodeKind.SubTree && id != null;
            title = isSubTree ? id : element.Name;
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

            foreach (var attribute in element.Attributes)
            {
                if (isSubTree && attribute.Name == "id") continue;
                if (SwitchAnalyzer.IsSwitch(element.Name) && attribute.Name.StartsWith("case_")) continue;
                mainContainer.Add(CreateRow(attribute));
            }

            if (element.Children.Count == 0 && kind != GraphNodeKind.Control && kind != GraphNodeKind.Decorator) return;
            Output = CreatePort(Direction.Output);
            mainContainer.Add(Output);
        }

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

        static VisualElement CreateRow(XmlTextAttribute attribute)
        {
            var row = new VisualElement { tooltip = attribute.Name + ": " + attribute.Value };
            row.AddToClassList("kodama-row");

            // 式は長いので、名前を出さず、折り返して全部見せる
            if (attribute.Name == "if" || attribute.Name == "code")
            {
                row.AddToClassList("kodama-expression");
            }
            else
            {
                var name = new Label(attribute.Name);
                name.AddToClassList("kodama-row-name");
                row.Add(name);
            }

            var value = new Label(attribute.Value);
            value.AddToClassList("kodama-row-value");
            row.Add(value);
            return row;
        }
    }
}
