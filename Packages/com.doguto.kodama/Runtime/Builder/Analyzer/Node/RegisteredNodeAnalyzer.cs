using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // ComponentRegistry に登録したノード. 未登録の種別は、strict でなければ子の数で決める
    internal static class RegisteredNodeAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            var schema = ComponentRegistry.GetSchema(element.Name);
            if (schema == null && context.Strict) throw Error(element, $"unknown node type '{element.Name}'");

            var category = schema?.Category;
            if (category == ComponentCategory.ScriptFunction)
            {
                throw Error(element, $"'{element.Name}' is a script function: call it inside <If if=\"...\"> or <While if=\"...\">, e.g. if=\"{element.Name}(...)\"");
            }

            var ports = GetPorts(element);
            if (element.Children.Count == 0)
            {
                if (category == ComponentCategory.Decorator) throw Error(element, $"'{element.Name}' is a decorator and needs exactly one child");
                if (category == ComponentCategory.Control) throw Error(element, $"'{element.Name}' is a control node and needs at least one child");
                return new IrAction(element.Name, element.Location, element.Name, ports);
            }

            if (category == ComponentCategory.Action || category == ComponentCategory.SyncAction) throw Error(element, $"'{element.Name}' is an action and cannot have a child");

            if (category == ComponentCategory.Decorator || (schema == null && element.Children.Count == 1))
            {
                if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> (a custom decorator) must have exactly one child");
                return new IrCustomDecorator(element.Name, element.Location, element.Name, ports, NodeAnalyzer.Analyze(element.Children[0], context));
            }
            return new IrCustomControl(element.Name, element.Location, element.Name, ports, NodeAnalyzer.AnalyzeChildren(element, context));
        }

        public static bool IsKey(string text) => text.Length >= 2 && text[0] == '{' && text[text.Length - 1] == '}';

        static IrPort[] GetPorts(XmlElement element)
        {
            var ports = new IrPort[element.Attributes.Count];
            for (var i = 0; i < ports.Length; i++)
            {
                var attribute = element.Attributes[i];
                if (IsKey(attribute.Value))
                {
                    var key = attribute.Value.Substring(1, attribute.Value.Length - 2);
                    if (key.Length > 0 && key[0] == '@') throw Error(element, RootKeyMessage);
                    ports[i] = new IrPort(attribute.Name, true, key);
                }
                else
                {
                    ports[i] = new IrPort(attribute.Name, false, attribute.Value);
                }
            }
            return ports;
        }
    }
}
