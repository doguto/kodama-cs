namespace Kodama
{
    // ポートで C# の型が決まったキー. Location は型を決めた最初のポート
    internal readonly struct IrKey
    {
        public readonly SlotType Type;
        public readonly Location Location;

        public IrKey(SlotType type, Location location)
        {
            Type = type;
            Location = location;
        }
    }
}
