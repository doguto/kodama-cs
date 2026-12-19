using System;

namespace Kodama
{
    // すぐ終わる葉. Running を返さず、1 tick の中で続けて実行される. Action の枠を使わない
    public abstract class SyncActionNode : Node
    {
        protected SyncActionNode() : base(false)
        {
        }

        protected new static NodeResult Done(Status status)
        {
            if (status == Status.Running) throw new InvalidOperationException("SyncActionNode cannot return Running");
            return Node.Done(status);
        }
    }
}
