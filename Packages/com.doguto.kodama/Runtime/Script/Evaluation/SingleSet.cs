namespace Kodama
{
    internal sealed class SingleSet : ScriptAssigner
    {
        readonly Slot<float> slot;
        readonly ScriptEvaluator<double> value;

        public SingleSet(Slot<float> slot, ScriptEvaluator<double> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute() => slot.Write((float)value.Evaluate());
    }
}
