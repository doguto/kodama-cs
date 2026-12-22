namespace Kodama
{
    // Limit が負なら無限
    internal sealed class IrRetry : IrNode
    {
        public readonly int Limit;
        public readonly IrNode Child;

        public IrRetry(string name, Location location, int limit, IrNode child) : base(name, location)
        {
            Limit = limit;
            Child = child;
        }
    }
}
