using UnityEngine.Assertions;

namespace Kodama
{
    // 最適化でまとめた、すぐ終わる子だけの Fallback. 子を strand に積まず、その場で順に Tick する
    internal sealed class SyncFallbackNode : SyncActionNode
    {
        // Builder が設定
        internal Node[] Children;

        // 子が例外を投げたら、次の tick はその子から. 積んでいたときと同じ
        int resume;

        public override NodeResult Tick()
        {
            var children = Children;
            for (; resume < children.Length; resume++)
            {
                var child = children[resume];
                child.RecordEnter();
                var status = (Status)child.Tick();
                Assert.IsFalse(status == Status.Running, RunningMessage);
                child.RecordExit(status);
                if (status != Status.Success) continue;

                resume = 0;
                return NodeResult.Success;
            }

            resume = 0;
            return NodeResult.Failure;
        }

        // 子が例外を投げたあとに外されるときだけ呼ばれる. 積んでいたときと同じく、投げた子を Halt する
        public override void Halt()
        {
            Children[resume].Halt();
            Children[resume].RecordExit(Status.Idle);
            resume = 0;
        }
    }
}
