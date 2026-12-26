using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Kodama
{
    // Blackboard のキー付きの値と、リテラル用の名前の無い値は同じ型で扱う
    internal abstract class Slot
    {
        // 書き込みのたびに増える
        public uint Version;

        // While の条件が読むスロットだけが持つ
        public Blackboard Blackboard;

        public abstract SlotType Type { get; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Bump()
        {
            Version++;
            if (Blackboard != null) Blackboard.WatchedVersion++;
        }

        // 同じ型のスロットから値だけを写す. 版は変えない
        public abstract void CopyValue(Slot source);
    }

    internal sealed class Slot<T> : Slot
    {
        // 利用者の Equals を呼ばず、ボックス化もしない型だけを比べる
        static readonly bool isComparable = typeof(T).IsPrimitive || typeof(T) == typeof(string);

        public T Value;

        public override SlotType Type => SlotType<T>.Instance;

        // センサの値のように同じ値が毎 tick 書かれても、条件を評価し直さない
        public void Write(T value)
        {
            var isSame = Blackboard != null && isComparable && EqualityComparer<T>.Default.Equals(Value, value);
            Value = value;
            if (isSame) Version++;
            else Bump();
        }

        public override void CopyValue(Slot source) => Value = ((Slot<T>)source).Value;
    }
}
