namespace Kodama
{
    internal sealed class DoubleUpdate<TOperator> : ScriptAssigner where TOperator : struct, IFloatOperator
    {
        readonly Slot<double> slot;
        readonly ScriptFloatEvaluator value;

        public DoubleUpdate(Slot<double> slot, ScriptFloatEvaluator value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = default(TOperator).Apply(slot.Value, value.Evaluate());
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
