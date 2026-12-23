namespace Kodama
{
    // Blackboard のキー付きの値と、リテラル用の名前の無い値は同じ型で扱う
    internal abstract class Slot
    {
        // 書き込みのたびに増える
        public uint Version;

        public abstract SlotType Type { get; }

        public void Bump() => Version++;

        // 同じ型のスロットから値だけを写す. 版は変えない
        public abstract void CopyValue(Slot source);
    }

    internal sealed class Slot<T> : Slot
    {
        public T Value;

        public override SlotType Type => SlotType<T>.Instance;

        public override void CopyValue(Slot source) => Value = ((Slot<T>)source).Value;
    }
}
