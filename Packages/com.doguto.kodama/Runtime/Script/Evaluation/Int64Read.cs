namespace Kodama
{
    internal sealed class Int64Read : ScriptIntegerEvaluator
    {
        readonly Slot<long> slot;

        public Int64Read(Slot<long> slot) => this.slot = slot;

        public override long Evaluate() => slot.Value;
    }
}
