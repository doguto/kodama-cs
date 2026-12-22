namespace Kodama
{
    internal sealed class IrDecorator : IrNode
    {
        public readonly IrDecoratorKind Kind;
        public readonly IrNode Child;

        public IrDecorator(string name, Location location, IrDecoratorKind kind, IrNode child) : base(name, location)
        {
            Kind = kind;
            Child = child;
        }
    }
}
