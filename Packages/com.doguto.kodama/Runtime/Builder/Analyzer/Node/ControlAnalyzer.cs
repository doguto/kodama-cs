using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 組み込みの制御ノード. 子は 1 つ以上
    internal static class ControlAnalyzer
    {
        public static IrNode Analyze(XmlElement element, IrControlKind kind, AnalyzerContext context)
        {
            CheckAttributes(element);
            return new IrControl(element.Name, element.Location, kind, NodeAnalyzer.AnalyzeChildren(element, context));
        }

        public static IrNode AnalyzeParallel(XmlElement element, AnalyzerContext context)
        {
            CheckAttributes(element, "success_count", "failure_count");
            var success = ReadThreshold(element, "success_count");
            var failure = ReadThreshold(element, "failure_count");
            var children = NodeAnalyzer.AnalyzeChildren(element, context);
            success = ResolveThreshold(success, children.Length, children.Length);
            failure = ResolveThreshold(failure, 1, children.Length);
            CheckThresholds(element, success, failure, children.Length);

            // 失敗数が「子の数 - 成功のしきい値」を超えたら成功には届かないので、そこで Failure にする（BT.CPP と同じ）
            if (failure > children.Length - success + 1) failure = children.Length - success + 1;
            return new IrParallel(element.Name, element.Location, success, failure, children);
        }

        public static IrNode AnalyzeParallelAll(XmlElement element, AnalyzerContext context)
        {
            CheckAttributes(element, "max_failures");
            var failure = ReadThreshold(element, "max_failures");
            var children = NodeAnalyzer.AnalyzeChildren(element, context);
            failure = ResolveThreshold(failure, 1, children.Length);
            CheckThresholds(element, children.Length, failure, children.Length);
            return new IrParallelAll(element.Name, element.Location, failure, children);
        }

        // 省略は 0
        static int ReadThreshold(XmlElement element, string name)
        {
            var value = element.GetAttributeValue(name);
            if (value == null) return 0;
            if (!TryParseInteger(value, out var threshold)) throw Error(element, $"<{element.Name}> {name}=\"{value}\" is not an integer");
            return threshold;
        }

        // >0: その数、<0: 子の数 + 値 + 1（-1 は全部）、0: 既定値
        static int ResolveThreshold(int value, int defaultValue, int childCount)
        {
            if (value > 0) return value;
            if (value < 0) return childCount + value + 1;
            return defaultValue;
        }

        // 範囲の外だと、決着が付かないか、子を tick する前に決まってしまう
        static void CheckThresholds(XmlElement element, int success, int failure, int childCount)
        {
            if (success < 1 || success > childCount || failure < 1 || failure > childCount)
            {
                throw Error(element, $"<{element.Name}> thresholds must be between 1 and the number of children ({childCount})");
            }
        }
    }
}
