namespace Kodama
{
    // 登録した Action・SyncAction
    internal sealed class IrAction : IrNode
    {
        public readonly string Type;
        public readonly IrPort[] Ports;

        public IrAction(string name, Location location, string type, IrPort[] ports) : base(name, location)
        {
            Type = type;
            Ports = ports;
        }
    }
}
