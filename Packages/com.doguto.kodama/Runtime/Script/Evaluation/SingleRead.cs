namespace Kodama
{
    internal sealed class SingleRead : ScriptEvaluator<double>
    {
        readonly Slot<float> slot;

        public SingleRead(Slot<float> slot) => this.slot = slot;

        public override double Evaluate() => slot.Value;
    }
}
