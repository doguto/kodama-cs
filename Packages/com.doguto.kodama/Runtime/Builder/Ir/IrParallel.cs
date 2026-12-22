namespace Kodama
{
    // しきい値は子の数から確定した値（1 から子の数まで）
    internal sealed class IrParallel : IrNode
    {
        public readonly int SuccessThreshold;
        public readonly int FailureThreshold;
        public readonly IrNode[] Children;

        public IrParallel(string name, Location location, int successThreshold, int failureThreshold, IrNode[] children) : base(name, location)
        {
            SuccessThreshold = successThreshold;
            FailureThreshold = failureThreshold;
            Children = children;
        }
    }
}
