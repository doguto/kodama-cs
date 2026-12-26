namespace Kodama
{
    // 期限まで留まってから子に入る
    internal sealed class DelayNode : DecoratorNode
    {
        readonly double duration;
        double deadline;
        bool waiting;

        internal DelayNode(int milliseconds)
        {
            duration = milliseconds / 1000.0;
        }

        public override NodeResult Tick()
        {
            if (!waiting)
            {
                deadline = Context.Now + duration;
                waiting = true;
            }

            if (Context.Now < deadline) return NodeResult.Running;
            waiting = false;
            return EnterChild();
        }

        public override void Halt() => waiting = false;
    }
}
