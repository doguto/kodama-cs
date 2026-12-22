namespace Kodama
{
    // x += v など. long で計算してからスロットの型にする
    internal sealed class Int32Update<TOperator> : ScriptAssigner where TOperator : struct, IIntegerOperator
    {
        readonly Slot<int> slot;
        readonly ScriptIntegerEvaluator value;

        public Int32Update(Slot<int> slot, ScriptIntegerEvaluator value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = unchecked((int)default(TOperator).Apply(slot.Value, value.Evaluate()));
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
