namespace Kodama
{
    // ツリーの種類ごとに 1 つ. 不変で、全個体で共有する
    public sealed class TreeTemplate
    {
        // 前順. 先頭が根
        readonly NodeFactory[] factories;

        // 根から葉までの最長チェーンのノード数
        readonly int maxDepth;

        internal TreeTemplate(NodeFactory[] factories, int maxDepth)
        {
            this.factories = factories;
            this.maxDepth = maxDepth;
        }

        // 個体を 1 つ作る
        public Tree Instantiate()
        {
            var nodes = new Node[factories.Length];
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i] = factories[i](nodes, maxDepth);
            }
            return new Tree(nodes, maxDepth);
        }
    }
}
