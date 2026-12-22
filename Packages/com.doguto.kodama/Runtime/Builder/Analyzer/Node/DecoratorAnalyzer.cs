using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 組み込みのデコレータ. 子はちょうど 1 つ
    internal static class DecoratorAnalyzer
    {
        public static IrNode Analyze(XmlElement element, IrDecoratorKind kind, NodeAnalyzer nodeAnalyzer)
        {
            CheckAttributes(element);
            return new IrDecorator(element.Name, element.Location, kind, nodeAnalyzer.AnalyzeOnlyChild(element));
        }

        // Repeat・Retry・Timeout・Delay. 2 つ目の属性名は BT.CPP での名前
        public static IrNode AnalyzeWithParameter(XmlElement element, NodeAnalyzer nodeAnalyzer)
        {
            switch (element.Name)
            {
                case "Repeat":
                {
                    var cycles = ReadParameter(element, "cycles", "num_cycles");
                    return new IrRepeat(element.Name, element.Location, cycles, nodeAnalyzer.AnalyzeOnlyChild(element));
                }
                case "Timeout":
                {
                    var milliseconds = ReadParameter(element, "milliseconds", "msec");
                    return new IrTimeout(element.Name, element.Location, milliseconds, nodeAnalyzer.AnalyzeOnlyChild(element));
                }
                case "Delay":
                {
                    var milliseconds = ReadParameter(element, "milliseconds", "delay_msec");
                    return new IrDelay(element.Name, element.Location, milliseconds, nodeAnalyzer.AnalyzeOnlyChild(element));
                }
                default:
                {
                    var attempts = ReadParameter(element, "attempts", "num_attempts");
                    return new IrRetry(element.Name, element.Location, attempts, nodeAnalyzer.AnalyzeOnlyChild(element));
                }
            }
        }

        static int ReadParameter(XmlElement element, string name, string alternative)
        {
            CheckAttributes(element, name, alternative);
            var attributeName = name;
            var value = element.GetAttributeValue(name);
            if (value == null)
            {
                attributeName = alternative;
                value = element.GetAttributeValue(alternative);
            }
            if (value == null) throw Error(element, $"<{element.Name}> requires '{name}'");
            if (!TryParseInteger(value, out var parameter)) throw Error(element, $"<{element.Name}> {attributeName}=\"{value}\" is not an integer");
            return parameter;
        }
    }
}
