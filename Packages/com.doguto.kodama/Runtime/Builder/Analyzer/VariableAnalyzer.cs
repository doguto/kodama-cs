using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Variable name type initial_value>. 初期値は 10-2 で型に合わせて読む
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
            return new IrVariable(name, type, initialValue, element.Location);
        }
    }
}
