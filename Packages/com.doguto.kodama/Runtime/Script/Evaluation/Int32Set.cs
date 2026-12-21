namespace Kodama
{
    internal sealed class Int32Set : ScriptAssigner
    {
        readonly Slot<int> slot;
        readonly ScriptIntegerEvaluator value;

        public Int32Set(Slot<int> slot, ScriptIntegerEvaluator value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = unchecked((int)value.Evaluate());
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
