using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Script code>. 子は持たない
    internal static class ScriptAnalyzer
    {
        public static IrNode Analyze(XmlElement element)
        {
            CheckAttributes(element, "code");
            if (element.Children.Count != 0) throw Error(element, "<Script> must not have children");
            var statements = ScriptParser.ParseStatements(GetRequiredAttribute(element, "code"), element.Location.File, element.GetValuePositions("code"));
            foreach (var statement in statements)
            {
                if (KeyNotation.IsRootKey(statement.Variable)) throw new KodamaBuildException(statement.Location, RootKeyMessage);
                CheckRootKeys(statement.Value);
            }
            return new IrScript(element.Name, element.Location, statements);
        }
    }
}
