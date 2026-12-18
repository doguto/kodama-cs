namespace Kodama
{
    // Instantiate のとき、生成された Bind に渡す. 番号は KodamaPorts の添字
    public readonly ref struct PortBinder
    {
        readonly Slot[] slots;

        internal PortBinder(Slot[] slots) => this.slots = slots;

        // 型は構築時に確かめてあるので、キャストは失敗しない
        public In<T> In<T>(int index) => new In<T>((Slot<T>)slots[index]);

        public Out<T> Out<T>(int index) => new Out<T>((Slot<T>)slots[index]);
    }
}
