namespace Kodama
{
    // <Variable>
    internal sealed class IrVariable
    {
        public readonly string Name;
        public readonly ScriptType Type;

        // 無ければ null
        public readonly string InitialValue;

        public readonly Location Location;

        public IrVariable(string name, ScriptType type, string initialValue, Location location)
        {
            Name = name;
            Type = type;
            InitialValue = initialValue;
            Location = location;
        }
    }
}
