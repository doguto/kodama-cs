namespace Kodama
{
    // Blackboard のキー付きの値と、リテラル用の名前の無い値は同じ型で扱う
    internal abstract class Slot
    {
        // 書き込みのたびに増える
        public uint Version;

        public abstract SlotType Type { get; }

        public void Bump() => Version++;
    }

    internal sealed class Slot<T> : Slot
    {
        public T Value;

        public override SlotType Type => SlotType<T>.Instance;
    }
}
