using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <If if else> と <While if else loop_count>. else の既定は If が Success、While が Failure. loop_count の既定は -1（無限）
    internal static class IfAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            var isWhile = element.Name == "While";
            if (isWhile) CheckAttributes(element, "if", "else", "loop_count");
            else CheckAttributes(element, "if", "else");
            if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> must have exactly one child");

            var otherwise = isWhile ? Status.Failure : Status.Success;
            var elseValue = element.GetAttributeValue("else");
            if (elseValue == "Failure" || elseValue == "FAILURE") otherwise = Status.Failure;
            else if (elseValue == "Success" || elseValue == "SUCCESS") otherwise = Status.Success;
            else if (elseValue != null) throw Error(element, $"<{element.Name}> else must be Success or Failure");

            var condition = ScriptBuilder.BuildCondition(element, context);
            if (!isWhile) return new IrIf(element.Name, element.Location, condition, otherwise, NodeAnalyzer.Analyze(element.Children[0], context));

            var loopCount = -1;
            var loopCountValue = element.GetAttributeValue("loop_count");
            if (loopCountValue != null && (!TryParseInteger(loopCountValue, out loopCount) || loopCount == 0 || loopCount < -1))
            {
                throw Error(element, "<While> loop_count must be -1 (endless) or a positive integer");
            }
            return new IrWhile(element.Name, element.Location, condition, otherwise, loopCount, NodeAnalyzer.Analyze(element.Children[0], context));
        }
    }
}
