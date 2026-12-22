namespace Kodama
{
    internal sealed class StringRead : ScriptStringEvaluator
    {
        readonly Slot<string> slot;

        public StringRead(Slot<string> slot) => this.slot = slot;

        public override string Evaluate() => slot.Value;
    }
}
