namespace Kodama
{
    internal sealed class IrDelay : IrNode
    {
        public readonly int Milliseconds;
        public IrNode Child;

        public IrDelay(string name, Location location, int milliseconds, IrNode child) : base(name, location)
        {
            Milliseconds = milliseconds;
            Child = child;
        }
    }
}
