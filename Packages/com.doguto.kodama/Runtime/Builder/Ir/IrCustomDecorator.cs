namespace Kodama
{
    // 登録したデコレータ
    internal sealed class IrCustomDecorator : IrNode
    {
        public readonly string Type;
        public readonly IrPort[] Ports;
        public readonly IrNode Child;

        public IrCustomDecorator(string name, Location location, string type, IrPort[] ports, IrNode child) : base(name, location)
        {
            Type = type;
            Ports = ports;
            Child = child;
        }
    }
}
