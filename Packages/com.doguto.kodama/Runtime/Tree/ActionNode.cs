namespace Kodama
{
    // XML に要素として書く葉. 1 tick に OnTick されるのは1つの ActionNode だけ
    public abstract class ActionNode : Node
    {
        bool running;

        protected ActionNode() : base(true)
        {
        }

        // Running でない状態から入ったとき、OnTick の前に1回呼ばれる
        protected virtual void OnStart()
        {
        }

        protected abstract Status OnTick();

        // Running 中に外から中断されたときだけ呼ばれる
        protected virtual void OnHalt()
        {
        }

        internal sealed override NodeResult TickCore()
        {
            if (!running)
            {
                OnStart();
                running = true;
            }

            var status = OnTick();
            if (status == Status.Running) return NodeResult.Stay();

            running = false;
            return NodeResult.Done(status);
        }

        internal sealed override void HaltCore()
        {
            if (!running) return;
            running = false;
            OnHalt();
        }
    }
}
