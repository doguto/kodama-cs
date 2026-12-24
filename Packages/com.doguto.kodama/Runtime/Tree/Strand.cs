using Unity.IL2CPP.CompilerServices;
using UnityEngine.Assertions;

namespace Kodama
{
    // 実行中のノードの stack. 先頭が根側で、末尾が次に tick される.
    // メインに1本と、Parallel の子ごとに1本ある.
    // 添字は Generator が決めたものだけで、ノードの書き間違いは届かないため、IL2CPP の検査を外す
    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    internal sealed class Strand
    {
        readonly Node[] nodes;

        // 積まれているノードの添字. Node[] は書き込みに型の確認が入って遅い. 容量は根から葉までの最長チェーン
        readonly int[] path;
        int pathSize;

        // Check するノードの path 内の位置
        readonly int[] checkpoints;
        int checkpointCount;

        // Start されてまだ積んでいない根. 入る前に Check されないよう、Start では積まない
        int pendingRoot = NodeResult.NoChild;

        internal Strand(Node[] nodes, int maxDepth)
        {
            this.nodes = nodes;
            path = new int[maxDepth];
            checkpoints = new int[maxDepth];
        }

        internal bool IsRunning => pathSize != 0 || pendingRoot != NodeResult.NoChild;

        internal void Start(int root) => pendingRoot = root;

        internal Status Tick()
        {
            NodeResult result = default;
            var isActionTicked = false;

            if (pendingRoot != NodeResult.NoChild)
            {
                result = NodeResult.EnterChild(pendingRoot);
                pendingRoot = NodeResult.NoChild;
            }
            else
            {
                var interrupted = false;

                // Check するノードを根に近い順に Check する. Running でなければ、その上を外してそのノードの結果にする
                for (var checkpoint = 0; checkpoint < checkpointCount; checkpoint++)
                {
                    var position = checkpoints[checkpoint];
                    var status = nodes[path[position]].Check();
                    if (status == Status.Running) continue;

                    Truncate(position + 1);
                    result = NodeResult.Done(status);
                    interrupted = true;
                    break;
                }

                if (!interrupted)
                {
                    var head = nodes[path[pathSize - 1]];
                    isActionTicked = head.UsesActionSlot;
                    result = head.Tick();
                }
            }

            while (true)
            {
                if (result.NextChild != NodeResult.NoChild)
                {
                    var node = nodes[result.NextChild];
                    if (node.NeedCheck) checkpoints[checkpointCount++] = pathSize;
                    path[pathSize++] = result.NextChild;
                    node.RecordEnter();

                    if (node.UsesActionSlot)
                    {
                        // 次の tick に先端として Tick する
                        if (isActionTicked) return Status.Running;
                        isActionTicked = true;
                    }

                    result = node.Tick();
                    continue;
                }

                if (result.Status == Status.Running)
                {
                    // Check するノードが先端に留まると、次の tick で Tick が入り直しとして呼ばれてしまう
                    Assert.IsFalse(nodes[path[pathSize - 1]].NeedCheck);
                    return Status.Running;
                }

                pathSize--;
                nodes[path[pathSize]].RecordExit(result.Status);
                if (checkpointCount != 0 && checkpoints[checkpointCount - 1] == pathSize) checkpointCount--;
                if (pathSize == 0) return result.Status;
                result = nodes[path[pathSize - 1]].Next(result.Status);
            }
        }

        internal void Halt()
        {
            pendingRoot = NodeResult.NoChild;
            Truncate(0);
        }

        // length より上を、先端から Halt して外す
        void Truncate(int length)
        {
            while (pathSize > length)
            {
                nodes[path[pathSize - 1]].Halt();
                pathSize--;
                nodes[path[pathSize]].RecordExit(Status.Idle);
                if (checkpointCount != 0 && checkpoints[checkpointCount - 1] == pathSize) checkpointCount--;
            }
        }
    }
}
