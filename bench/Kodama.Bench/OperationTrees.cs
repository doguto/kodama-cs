using System.Linq;

namespace Kodama.Bench
{
    // 操作を 1 つに絞った小さなツリー. C++ 版の bench/trees/kodama/operations/ と同じ形. 入口の id は Main
    static class OperationTrees
    {
        const string Variable = "<Variable name='x' type='int' initial_value='1'/>";

        public static string Leaf() => Wrap("<Noop/>");

        public static string Wide(int count) => Wrap($"<Sequence>{Repeat("<Noop/>", count)}</Sequence>");

        public static string Depth(int depth) => Wrap($"{Repeat("<Sequence>", depth)}<Running/>{Repeat("</Sequence>", depth)}");

        public static string Check(int depth) => Wrap($"{Variable}{Repeat("<While if='IsPositive(x: x)'>", depth)}<Running/>{Repeat("</While>", depth)}");

        public static string Script(int count) => Wrap($"{Variable}<Sequence>{Repeat("<Script code='x += 1'/>", count)}</Sequence>");

        public static string SubTree(int depth)
        {
            var callees = Enumerable.Range(1, depth - 1).Select(level => $"<Tree id='Level{level}'><SubTree id='Level{level - 1}' x='{{x}}'/></Tree>");
            return $"<Kodama><Tree id='Main'>{Variable}<SubTree id='Level{depth - 1}' x='{{x}}'/></Tree>"
                + $"<Tree id='Level0'><Observe value='{{x}}'/></Tree>{string.Concat(callees)}</Kodama>";
        }

        static string Wrap(string body) => $"<Kodama><Tree id='Main'>{body}</Tree></Kodama>";

        static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
    }
}
