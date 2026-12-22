using System.Collections.Generic;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Tree> 1 つを解析する. <Variable> を先に並べ、ノードは 1 つだけ
    internal static class TreeAnalyzer
    {
        public static IrTree Analyze(string id, XmlElement tree, bool strict)
        {
            var variables = new List<IrVariable>();
            XmlElement body = null;
            foreach (var element in tree.Children)
            {
                if (element.Name == "Variable")
                {
                    if (body != null) throw Error(element, $"<Variable> must come before the node of <Tree id=\"{id}\">");
                    var variable = VariableAnalyzer.Analyze(element);
                    foreach (var defined in variables)
                    {
                        if (defined.Name == variable.Name) throw Error(element, $"duplicate <Variable {variable.Name}>");
                    }
                    variables.Add(variable);
                    continue;
                }

                if (body != null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");
                body = element;
            }
            if (body == null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");

            var context = new AnalyzerContext(strict);
            var root = NodeAnalyzer.Analyze(body, context);
            return new IrTree(root, variables.ToArray(), context.Keys);
        }
    }
}
