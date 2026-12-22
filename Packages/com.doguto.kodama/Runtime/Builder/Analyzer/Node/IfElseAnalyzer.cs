using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <IfElse if>. 子は then と else の 2 つ
    internal static class IfElseAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            CheckAttributes(element, "if");
            if (element.Children.Count != 2) throw Error(element, "<IfElse> must have exactly two children (then and else)");
            var condition = ScriptBuilder.BuildCondition(element, context);
            return new IrIfElse(element.Name, element.Location, condition, NodeAnalyzer.Analyze(element.Children[0], context), NodeAnalyzer.Analyze(element.Children[1], context));
        }
    }
}
