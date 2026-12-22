namespace Kodama
{
    internal sealed class Int64Update<TOperator> : ScriptAssigner where TOperator : struct, IIntegerOperator
    {
        readonly Slot<long> slot;
        readonly ScriptIntegerEvaluator value;

        public Int64Update(Slot<long> slot, ScriptIntegerEvaluator value)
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
