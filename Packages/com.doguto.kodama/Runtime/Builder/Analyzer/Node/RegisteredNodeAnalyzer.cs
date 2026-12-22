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

            var ports = GetPorts(element, schema, context);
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

        // 未登録の種別は検査しない
        static IrPort[] GetPorts(XmlElement element, ComponentSchema schema, AnalyzerContext context)
        {
            var ports = new IrPort[element.Attributes.Count];
            for (var i = 0; i < ports.Length; i++)
            {
                var attribute = element.Attributes[i];
                var isKey = KeyNotation.IsKey(attribute.Value);
                var text = isKey ? KeyNotation.GetKeyName(attribute.Value) : attribute.Value;
                if (isKey && KeyNotation.IsRootKey(text)) throw Error(element, RootKeyMessage);
                ports[i] = new IrPort(attribute.Name, isKey, text);
                if (schema == null)
                {
                    if (isKey) AnalyzerContext.AddKey(context.Keys, text, new IrKey(null, false, false, element.Location));
                    continue;
                }

                var port = schema.GetPort(attribute.Name);
                if (port == null) throw Error(element, $"<{element.Name}> has no port '{attribute.Name}'");
                if (isKey)
                {
                    AnalyzerContext.AddKey(context.Keys, text, new IrKey(port.Type, true, port.IsOutput, element.Location));
                    continue;
                }

                var description = $"port '{attribute.Name}' of <{element.Name}>";
                if (port.IsOutput) throw Error(element, $"{description} is an output and needs a {{key}}");
                CheckLiteral(element.Location, description, port.Type, text);
            }

            if (schema == null) return ports;
            foreach (var port in schema.Ports)
            {
                if (!port.HasDefault && element.GetAttributeValue(port.Name) == null) throw Error(element, $"<{element.Name}> requires port '{port.Name}'");
            }
            return ports;
        }
    }
}
