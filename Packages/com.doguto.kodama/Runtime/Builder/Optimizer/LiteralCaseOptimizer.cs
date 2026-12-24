using System.Collections.Generic;

namespace Kodama
{
    // Switch の case のうち、条件が true か false に決まっているものを外す
    internal static class LiteralCaseOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrSwitch switchNode)) return node;

            var cases = new List<ScriptExpression>();
            var children = new List<IrNode>();
            // 最後の子は default. 必ず選ばれる case があれば、その子を default にして、後ろは捨てる
            var defaultChild = switchNode.Children[switchNode.Cases.Length];
            for (var i = 0; i < switchNode.Cases.Length; i++)
            {
                if (switchNode.Cases[i] is ScriptBooleanLiteralExpression literal)
                {
                    if (!literal.Value) continue;
                    defaultChild = switchNode.Children[i];
                    break;
                }
                cases.Add(switchNode.Cases[i]);
                children.Add(switchNode.Children[i]);
            }

            if (cases.Count == 0) return defaultChild;
            if (cases.Count == switchNode.Cases.Length) return node;
            children.Add(defaultChild);
            return new IrSwitch(switchNode.Name, switchNode.Location, cases.ToArray(), children.ToArray());
        }
    }
}
