namespace Kodama
{
    // 期限を過ぎたら子を Halt して Failure
    internal sealed class TimeoutNode : DecoratorNode
    {
        readonly double duration;
        double deadline;

        internal TimeoutNode(int milliseconds)
        {
            duration = milliseconds / 1000.0;
        }

        public override NodeResult Tick()
        {
            if (duration <= 0) return NodeResult.Failure;
            deadline = Context.Now + duration;
            return EnterChild();
        }

        public override Status Check() => Context.Now < deadline ? Status.Running : Status.Failure;

        public override NodeResult Next(Status child) => (NodeResult)child;
    }
}
