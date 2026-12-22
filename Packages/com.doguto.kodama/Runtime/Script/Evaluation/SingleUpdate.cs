namespace Kodama
{
    // x += v など. double で計算してからスロットの型にする
    internal sealed class SingleUpdate<TOperator> : ScriptAssigner where TOperator : struct, IFloatOperator
    {
        readonly Slot<float> slot;
        readonly ScriptEvaluator<double> value;

        public SingleUpdate(Slot<float> slot, ScriptEvaluator<double> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute()
        {
            var newValue = (float)default(TOperator).Apply(slot.Value, value.Evaluate());
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
