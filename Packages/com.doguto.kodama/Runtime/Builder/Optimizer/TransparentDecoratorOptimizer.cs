namespace Kodama
{
    // 子の結果をそのまま返すデコレータを外す. 1 回だけの Repeat・Retry と、待たない Delay
    internal static class TransparentDecoratorOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            switch (node)
            {
                case IrRepeat repeat when repeat.Limit == 1: return repeat.Child;
                case IrRetry retry when retry.Limit == 1: return retry.Child;
                case IrDelay delay when delay.Milliseconds <= 0: return delay.Child;
            }
            return node;
        }
    }
}
