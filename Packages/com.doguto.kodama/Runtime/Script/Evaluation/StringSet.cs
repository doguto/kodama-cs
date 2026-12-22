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

        public override void Execute()
        {
            var newValue = value.Evaluate();
            if (slot.Value == newValue) return;
            slot.Value = newValue;
            slot.Bump();
        }
    }
}
