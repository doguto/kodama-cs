using System;

namespace Kodama
{
    // すぐ終わる葉. Running を返さず、1 tick の中で続けて実行される. Action の枠を使わない
    public abstract class SyncActionNode : Node
    {
        protected SyncActionNode() : base(false)
        {
        }

        protected abstract Status Tick();

        internal sealed override NodeResult TickCore()
        {
            var status = Tick();
            if (status == Status.Running) throw new InvalidOperationException($"{GetType()} is a SyncActionNode and cannot return Running");
            return NodeResult.Done(status);
        }
    }
}
