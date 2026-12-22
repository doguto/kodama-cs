namespace Kodama
{
    // 全部の子の終了を待つ. FailureThreshold は子の数から確定した値
    internal sealed class IrParallelAll : IrNode
    {
        public readonly int FailureThreshold;
        public readonly IrNode[] Children;

        public IrParallelAll(string name, Location location, int failureThreshold, IrNode[] children) : base(name, location)
        {
            FailureThreshold = failureThreshold;
            Children = children;
        }
    }
}
