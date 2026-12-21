namespace Kodama
{
    internal readonly struct BlackboardKey
    {
        public readonly string Name;
        public readonly SlotType Type;

        public BlackboardKey(string name, SlotType type)
        {
            Name = name;
            Type = type;
        }
    }
}
