namespace Kodama
{
    // 子が 1 つだけの Sequence・SequenceWithMemory・Fallback・Parallel・ParallelAll を、その子に置き換える.
    // 子が 1 つなら Parallel のしきい値はどちらも 1 なので、子の結果がそのまま返る
    internal static class SingleChildOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            var children = node switch
            {
                IrControl control => control.Children,
                IrParallel parallel => parallel.Children,
                IrParallelAll parallel => parallel.Children,
                _ => null,
            };
            return children?.Length == 1 ? children[0] : node;
        }
    }
}
