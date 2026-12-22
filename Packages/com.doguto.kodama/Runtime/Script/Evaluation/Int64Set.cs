namespace Kodama
{
    internal sealed class Int64Set : ScriptAssigner
    {
        readonly Slot<long> slot;
        readonly ScriptEvaluator<long> value;

        public Int64Set(Slot<long> slot, ScriptEvaluator<long> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = value.Evaluate();
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
