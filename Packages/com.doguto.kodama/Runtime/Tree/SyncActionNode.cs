using System;

namespace Kodama
{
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
