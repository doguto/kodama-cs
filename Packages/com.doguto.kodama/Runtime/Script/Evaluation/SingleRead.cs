namespace Kodama
{
    internal sealed class SingleRead : ScriptFloatEvaluator
    {
        readonly Slot<float> slot;

        public SingleRead(Slot<float> slot) => this.slot = slot;

        public override double Evaluate() => slot.Value;
    }
}
