namespace Kodama
{
    // 時間が 0 以下の Timeout を Failure の定数にする. 子を実行する前に時間切れになる
    internal static class ExpiredTimeoutOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrTimeout timeout)) return node;
            if (timeout.Milliseconds > 0) return node;
            return new IrConstant(timeout.Name, timeout.Location, Status.Failure);
        }
    }
}
