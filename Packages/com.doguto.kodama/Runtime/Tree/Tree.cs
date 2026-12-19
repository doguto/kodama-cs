namespace Kodama
{
    public sealed class Tree
    {
        internal readonly Node[] Nodes;
        internal readonly int MaxDepth;

        readonly Strand main;

        // nodes は前順. 先頭が根
        internal Tree(Node[] nodes, int maxDepth)
        {
            Nodes = nodes;
            MaxDepth = maxDepth;
            for (var index = 0; index < nodes.Length; index++) nodes[index].Index = index;

            main = new Strand(this);
            main.Start(0);
        }

        public bool IsRunning => main.IsRunning;

        // 終わったあとは Reset するまで Idle を返す
        public Status Tick() => main.IsRunning ? main.Tick() : Status.Idle;

        public void Halt() => main.Halt();

        public void Reset()
        {
            main.Halt();
            main.Start(0);
        }

        internal int[] GetRunningPath() => main.GetPath();
    }
}
