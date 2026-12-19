namespace Kodama
{
    // 実行中のノードの stack. 先頭が根側で、末尾が次に tick される.
    // メインに1本と、Parallel の子ごとに1本ある
    internal sealed class Strand
    {
        readonly Node[] nodes;

        // 容量は根から葉までの最長チェーン. tick 中は確保しない
        readonly Node[] path;
        int pathSize;

        // Start されてまだ積んでいない根. 入る前に Halt されないよう、Start では積まない
        int pendingRoot = NodeResult.NoChild;

        internal Strand(Tree tree)
        {
            nodes = tree.Nodes;
            path = new Node[tree.MaxDepth];
        }

        internal bool IsRunning => pathSize != 0 || pendingRoot != NodeResult.NoChild;

        internal void Start(int root) => pendingRoot = root;

        internal Status Tick()
        {
            NodeResult result;
            var isActionTicked = false;

            if (pendingRoot != NodeResult.NoChild)
            {
                result = NodeResult.EnterChild(pendingRoot);
                pendingRoot = NodeResult.NoChild;
            }
            else
            {
                var head = path[pathSize - 1];
                isActionTicked = head.UsesActionSlot;
                result = head.Tick();
            }

            while (true)
            {
                if (result.NextChild != NodeResult.NoChild)
                {
                    var node = nodes[result.NextChild];
                    path[pathSize++] = node;

                    if (node.UsesActionSlot)
                    {
                        // 次の tick に先端として Tick する
                        if (isActionTicked) return Status.Running;
                        isActionTicked = true;
                    }

                    result = node.Tick();
                    continue;
                }

                if (result.Status == Status.Running) return Status.Running;

                pathSize--;
                if (pathSize == 0) return result.Status;
                result = path[pathSize - 1].Next(result.Status);
            }
        }

        // 先端から Halt して外す
        internal void Halt()
        {
            pendingRoot = NodeResult.NoChild;
            while (pathSize > 0)
            {
                path[pathSize - 1].Halt();
                pathSize--;
            }
        }

        internal int[] GetPath()
        {
            var indices = new int[pathSize];
            for (var position = 0; position < pathSize; position++) indices[position] = path[position].Index;
            return indices;
        }
    }
}
