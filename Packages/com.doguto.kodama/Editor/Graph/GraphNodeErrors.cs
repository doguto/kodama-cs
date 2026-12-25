using System.Linq;

namespace Kodama.Editor
{
    // 1 つのノードだけで分かる誤り. Analyzer は最初の誤りで止まるので、これはすべてのノードで別に調べる. 属性の値は GraphPort が調べる
    internal static class GraphNodeErrors
    {
        // 正しければ null
        public static string Get(XmlTextElement element)
        {
            var count = element.Children.Count;
            if (SwitchAnalyzer.IsSwitch(element.Name))
            {
                var caseCount = element.Attributes.Count(attribute => attribute.Name.StartsWith("case_", System.StringComparison.Ordinal));
                return count == caseCount + 1 ? null : $"needs {caseCount + 1} children (one per case and a default)";
            }
            if (element.Name == "IfElse") return count == 2 ? null : "needs two children (then and else)";

            switch (GraphNodeKinds.Get(element.Name))
            {
                case GraphNodeKind.Control: return count == 0 ? "needs a child" : null;
                case GraphNodeKind.Decorator: return count == 1 ? null : "needs exactly one child";
                case GraphNodeKind.Unknown: return $"unknown node type '{element.Name}'";
                default: return count == 0 ? null : "cannot have a child";
            }
        }
    }
}
