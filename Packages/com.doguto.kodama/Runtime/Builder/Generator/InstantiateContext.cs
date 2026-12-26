namespace Kodama
{
    // 個体を 1 つ作る間、NodeFactory と ScriptFactory に渡すもの
    internal sealed class InstantiateContext
    {
        // その個体の全ノード. 前順で、中身はあとから埋まる
        public readonly Node[] Nodes;

        public readonly int MaxDepth;

        // ツリーが使うキーのスロット. 並びは SlotLayout
        public readonly Slot[] Slots;

        public readonly InjectTable InjectTable;
        public readonly Context Context;
        public readonly Blackboard Blackboard;

        public InstantiateContext(Node[] nodes, int maxDepth, Slot[] slots, InjectTable injectTable, Context context, Blackboard blackboard)
        {
            Nodes = nodes;
            MaxDepth = maxDepth;
            Slots = slots;
            InjectTable = injectTable;
            Context = context;
            Blackboard = blackboard;
        }
    }
}
