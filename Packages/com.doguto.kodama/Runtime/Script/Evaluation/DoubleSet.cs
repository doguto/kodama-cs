namespace Kodama
{
    internal sealed class DoubleSet : ScriptAssigner
    {
        readonly Slot<double> slot;
        readonly ScriptEvaluator<double> value;

        public DoubleSet(Slot<double> slot, ScriptEvaluator<double> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute() => slot.Write(value.Evaluate());
    }
}
