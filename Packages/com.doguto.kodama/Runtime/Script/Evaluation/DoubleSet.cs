namespace Kodama
{
    internal sealed class DoubleSet : ScriptAssigner
    {
        readonly Slot<double> slot;
        readonly ScriptFloatEvaluator value;

        public DoubleSet(Slot<double> slot, ScriptFloatEvaluator value)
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
