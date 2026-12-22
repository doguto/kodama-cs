namespace Kodama
{
    internal sealed class Int32Read : ScriptEvaluator<long>
    {
        readonly Slot<int> slot;

        public Int32Read(Slot<int> slot) => this.slot = slot;

        public override long Evaluate() => slot.Value;
    }
}
