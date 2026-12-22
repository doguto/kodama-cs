namespace Kodama
{
    // スロットの型と評価の型が同じとき. int・float のスロットは Int32Read・SingleRead
    internal sealed class Read<T> : ScriptEvaluator<T>
    {
        readonly Slot<T> slot;

        public Read(Slot<T> slot) => this.slot = slot;

        public override T Evaluate() => slot.Value;
    }
}
