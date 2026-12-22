using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Script code>. 子は持たない
    internal static class ScriptAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            CheckAttributes(element, "code");
            if (element.Children.Count != 0) throw Error(element, "<Script> must not have children");
            return new IrScript(element.Name, element.Location, ScriptBuilder.BuildStatements(element, context));
        }
    }
}
