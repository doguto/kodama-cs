namespace Kodama
{
    internal sealed class DoubleRead : ScriptFloatEvaluator
    {
        readonly Slot<double> slot;

        public DoubleRead(Slot<double> slot) => this.slot = slot;

        public override double Evaluate() => slot.Value;
    }
}
