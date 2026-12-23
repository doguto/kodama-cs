namespace Kodama
{
    // 個体を 1 つ作る間、各 NodeFactory に渡すもの
    internal sealed class InstantiateContext
    {
        // その個体の全ノード. 前順で、中身はあとから埋まる
        public readonly Node[] Nodes;

        public readonly int MaxDepth;

        // ツリーが使うキーのスロット. 並びは SlotLayout
        public readonly Slot[] Slots;

        public readonly InjectTable InjectTable;

        public InstantiateContext(Node[] nodes, int maxDepth, Slot[] slots, InjectTable injectTable)
        {
            Nodes = nodes;
            MaxDepth = maxDepth;
            Slots = slots;
            InjectTable = injectTable;
        }
    }
}
