namespace Kodama
{
    // ノードのフィールドに置く. 中身はスロットへの参照 1 つ
    public readonly struct In<T>
    {
        readonly Slot<T> slot;

        internal In(Slot<T> slot) => this.slot = slot;

        public T Value => slot.Value;

        // 書かれるたびに変わる. 前に読んだときから書かれたかを見るのに使う
        public uint Version => slot.Version;
    }

    public readonly struct Out<T>
    {
        readonly Slot<T> slot;

        internal Out(Slot<T> slot) => this.slot = slot;

        public void Set(T value)
        {
            slot.Value = value;
            slot.Bump();
        }
    }
}
