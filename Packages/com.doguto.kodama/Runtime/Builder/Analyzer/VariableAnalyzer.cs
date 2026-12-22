using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Variable name type initial_value>
    internal static class VariableAnalyzer
    {
        public static IrVariable Analyze(XmlElement element)
        {
            string name = null;
            var type = ScriptType.Unknown;
            string initialValue = null;
            foreach (var attribute in element.Attributes)
            {
                switch (attribute.Name)
                {
                    case "name":
                        name = attribute.Value;
                        break;
                    case "type":
                        switch (attribute.Value)
                        {
                            case "int": type = ScriptType.Integer; break;
                            case "float": type = ScriptType.Float; break;
                            case "bool": type = ScriptType.Boolean; break;
                            case "string": type = ScriptType.String; break;
                            default: throw Error(element, "<Variable> type must be int, float, bool or string");
                        }
                        break;
                    case "initial_value":
                        initialValue = attribute.Value;
                        break;
                    default:
                        throw Error(element, $"<Variable> has no attribute '{attribute.Name}'");
                }
            }

            if (string.IsNullOrEmpty(name)) throw Error(element, "<Variable> requires 'name'");
            if (KeyNotation.IsRootKey(name)) throw Error(element, RootKeyMessage);
            if (type == ScriptType.Unknown) throw Error(element, "<Variable> requires 'type'");
            if (element.Children.Count != 0) throw Error(element, "<Variable> must not have children");
            if (initialValue != null)
            {
                // スクリプトの値の型（long・double・bool・string）で読む. bool は 1 と 0 を受け付けない
                var readable = type switch
                {
                    ScriptType.Integer => LiteralParserRegistry.GetParser<long>().TryParse(initialValue, out _),
                    ScriptType.Float => LiteralParserRegistry.GetParser<double>().TryParse(initialValue, out _),
                    ScriptType.Boolean => initialValue == "true" || initialValue == "false",
                    _ => true,
                };
                if (!readable) throw Error(element, $"<Variable {name}> initial_value: cannot read '{initialValue}' as {ScriptTypeChecker.GetName(type)}");
            }
            return new IrVariable(name, type, initialValue, element.Location);
        }
    }
}
