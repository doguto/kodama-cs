namespace Kodama
{
    internal sealed class IrControl : IrNode
    {
        public readonly IrControlKind Kind;
        public readonly IrNode[] Children;

        public IrControl(string name, Location location, IrControlKind kind, IrNode[] children) : base(name, location)
        {
            Kind = kind;
            Children = children;
        }
    }
}
