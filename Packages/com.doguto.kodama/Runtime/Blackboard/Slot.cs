using System.Collections.Generic;

namespace Kodama
{
    // Blackboard のキー付きの値と、リテラル用の名前の無い値は同じ型で扱う
    internal abstract class Slot
    {
        // まだ書かれていなければ、<Variable> の初期値を入れてよい
        public bool IsWritten { get; protected set; }

        // While の条件が読むスロットだけが持つ
        public Blackboard Blackboard;

        public abstract SlotType Type { get; }

        // 同じ型のスロットから値だけを写す. 書いたことにはしない
        public abstract void CopyValue(Slot source);
    }

    internal sealed class Slot<T> : Slot
    {
        public Slot() { }
        public Slot(T value) => Value = value;

        public T Value { get; private set; }

        public override SlotType Type => SlotType<T>.Instance;

        // センサの値のように同じ値が毎 tick 書かれても、条件を評価し直さない
        public void Write(T value)
        {
            var isChanged = Blackboard != null && !EqualityComparer<T>.Default.Equals(Value, value);
            Value = value;
            IsWritten = true;
            if (isChanged) Blackboard.WatchedVersion++;
        }

        public override void CopyValue(Slot source) => Value = ((Slot<T>)source).Value;
    }
}
