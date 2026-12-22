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
            if (name[0] == '@') throw Error(element, RootKeyMessage);
            if (type == ScriptType.Unknown) throw Error(element, "<Variable> requires 'type'");
            if (element.Children.Count != 0) throw Error(element, "<Variable> must not have children");
            if (initialValue != null && !CanRead(type, initialValue))
            {
                throw Error(element, $"<Variable {name}> initial_value: cannot read '{initialValue}' as {ScriptTypeChecker.GetName(type)}");
            }
            return new IrVariable(name, type, initialValue, element.Location);
        }

        // スクリプトの値の型（long・double・bool・string）で読む. bool は 1 と 0 を受け付けない
        static bool CanRead(ScriptType type, string text)
        {
            switch (type)
            {
                case ScriptType.Integer: return LiteralParserRegistry.GetParser<long>().TryParse(text, out _);
                case ScriptType.Float: return LiteralParserRegistry.GetParser<double>().TryParse(text, out _);
                case ScriptType.Boolean: return text == "true" || text == "false";
                default: return true;
            }
        }
    }
}
