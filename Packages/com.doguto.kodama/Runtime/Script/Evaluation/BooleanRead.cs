namespace Kodama
{
    internal sealed class BooleanRead : ScriptBooleanEvaluator
    {
        readonly Slot<bool> slot;

        public BooleanRead(Slot<bool> slot) => this.slot = slot;

        public override bool Evaluate() => slot.Value;
    }
}
