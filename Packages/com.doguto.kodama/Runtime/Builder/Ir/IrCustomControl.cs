namespace Kodama
{
    // 登録した制御ノード
    internal sealed class IrCustomControl : IrNode
    {
        public readonly string Type;
        public readonly IrPort[] Ports;
        public readonly IrNode[] Children;

        public IrCustomControl(string name, Location location, string type, IrPort[] ports, IrNode[] children) : base(name, location)
        {
            Type = type;
            Ports = ports;
            Children = children;
        }
    }
}
