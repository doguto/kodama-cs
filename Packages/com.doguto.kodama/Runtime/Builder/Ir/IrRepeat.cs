namespace Kodama
{
    // Limit が負なら無限
    internal sealed class IrRepeat : IrNode
    {
        public readonly int Limit;
        public readonly IrNode Child;

        public IrRepeat(string name, Location location, int limit, IrNode child) : base(name, location)
        {
            Limit = limit;
            Child = child;
        }
    }
}
