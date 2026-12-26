namespace Kodama
{
    internal sealed class StringSet : ScriptAssigner
    {
        readonly Slot<string> slot;
        readonly ScriptEvaluator<string> value;

        public StringSet(Slot<string> slot, ScriptEvaluator<string> value)
        {
            this.slot = slot;
            this.value = value;
        }

        public override void Execute() => slot.Write(value.Evaluate());
    }
}
