namespace Kodama
{
    internal sealed class IrTimeout : IrNode
    {
        public readonly int Milliseconds;
        public readonly IrNode Child;

        public IrTimeout(string name, Location location, int milliseconds, IrNode child) : base(name, location)
        {
            Milliseconds = milliseconds;
            Child = child;
        }
    }
}
