namespace Kodama
{
    internal sealed class Int32Set : ScriptAssigner
    {
        readonly Slot<int> slot;
        readonly ScriptEvaluator<long> value;

        public Int32Set(Slot<int> slot, ScriptEvaluator<long> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute() => slot.Write(unchecked((int)value.Evaluate()));
    }
}
