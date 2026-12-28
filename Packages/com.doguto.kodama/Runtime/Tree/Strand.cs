using System.Runtime.CompilerServices;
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

        // checkpoints のうち、毎 tick Check するもの（CanSkipCheck でないもの）の数
        int unwatchedCount;

        readonly Blackboard blackboard;
        readonly bool chainActions;
        uint checkedVersion;

        // Start されてまだ積んでいない根. 入る前に Check されないよう、Start では積まない
        const int NoRoot = -1;
        int pendingRoot = NoRoot;

        internal Strand(Node[] nodes, int maxDepth, Context context)
        {
            this.nodes = nodes;
            blackboard = context.Blackboard;
            chainActions = context.ChainActions;
            path = new int[maxDepth];
            checkpoints = new int[maxDepth];
        }

        internal bool IsRunning => pathSize != 0 || pendingRoot != NoRoot;

        internal void Start(int root) => pendingRoot = root;

        internal Status Tick()
        {
            NodeResult result = default;
            var isActionTicked = false;

            if (pendingRoot != NoRoot)
            {
                result = (NodeResult)~pendingRoot;
                pendingRoot = NoRoot;
            }
            else
            {
                var interrupted = false;

                // Check するノードを根に近い順に Check する. Running でなければ、その上を外してそのノードの結果にする
                var version = blackboard.WatchedVersion;
                if (unwatchedCount != 0 || version != checkedVersion)
                {
                    for (var checkpoint = 0; checkpoint < checkpointCount; checkpoint++)
                    {
                        var position = checkpoints[checkpoint];
                        var node = nodes[path[position]];
                        // 途中の Check が書き込むこともあるので、読み直して比べる
                        if (node.CanSkipCheck && blackboard.WatchedVersion == checkedVersion) continue;

                        var status = node.Check();
                        if (status == Status.Running) continue;

                        Truncate(position + 1);
                        result = (NodeResult)status;
                        interrupted = true;
                        break;
                    }

                    checkedVersion = version;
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
                if (result < 0)
                {
                    var child = ~(int)result;
                    var node = nodes[child];
                    if (node.NeedCheck)
                    {
                        checkpoints[checkpointCount++] = pathSize;
                        if (!node.CanSkipCheck) unwatchedCount++;
                    }

                    path[pathSize++] = child;
                    node.RecordEnter();

                    if (node.UsesActionSlot)
                    {
                        // 次の tick に先端として Tick する
                        if (isActionTicked && !chainActions) return Status.Running;
                        isActionTicked = true;
                    }

                    result = node.Tick();
                    continue;
                }

                if (result == NodeResult.Running)
                {
                    // Check するノードが先端に留まると、次の tick で Tick が入り直しとして呼ばれてしまう
                    Assert.IsFalse(nodes[path[pathSize - 1]].NeedCheck);
                    Assert.IsFalse(nodes[path[pathSize - 1]] is SyncActionNode, SyncActionNode.RunningMessage);
                    return Status.Running;
                }

                var finished = (Status)result;
                pathSize--;
                nodes[path[pathSize]].RecordExit(finished);
                PopCheckpoint();
                if (pathSize == 0) return finished;
                result = nodes[path[pathSize - 1]].Next(finished);
            }
        }

        internal void Halt()
        {
            pendingRoot = NoRoot;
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
                PopCheckpoint();
            }
        }

        // pathSize を減らしたあとに呼ぶ
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void PopCheckpoint()
        {
            if (checkpointCount == 0 || checkpoints[checkpointCount - 1] != pathSize) return;
            checkpointCount--;
            if (!nodes[path[pathSize]].CanSkipCheck) unwatchedCount--;
        }
    }
}
