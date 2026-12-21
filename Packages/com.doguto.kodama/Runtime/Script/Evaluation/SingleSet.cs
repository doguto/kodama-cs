namespace Kodama
{
    internal sealed class SingleSet : ScriptAssigner
    {
        readonly Slot<float> slot;
        readonly ScriptFloatEvaluator value;

        public SingleSet(Slot<float> slot, ScriptFloatEvaluator value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = (float)value.Evaluate();
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
