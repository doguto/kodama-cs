using UnityEngine.Assertions;

namespace Kodama
{
    // 最適化でまとめた、すぐ終わる子だけの Sequence. 子を strand に積まず、その場で順に Tick する
    internal sealed class SyncSequenceNode : SyncActionNode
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
                if (status != Status.Failure) continue;

                resume = 0;
                return NodeResult.Failure;
            }

            resume = 0;
            return NodeResult.Success;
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
