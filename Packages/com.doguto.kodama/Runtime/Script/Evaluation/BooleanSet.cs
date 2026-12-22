namespace Kodama
{
    internal sealed class BooleanSet : ScriptAssigner
    {
        readonly Slot<bool> slot;
        readonly ScriptEvaluator<bool> value;

        public BooleanSet(Slot<bool> slot, ScriptEvaluator<bool> value)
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
