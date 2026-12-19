namespace Kodama
{
    public abstract class ActionNode : Node
    {
        bool running;

        protected ActionNode() : base(true)
        {
        }

        protected virtual void OnStart()
        {
        }

        protected abstract Status OnTick();

        protected virtual void OnHalt()
        {
        }

        public sealed override NodeResult Tick()
        {
            if (!running)
            {
                OnStart();
                running = true;
            }

            var status = OnTick();
            if (status == Status.Running) return NodeResult.Stay();

            running = false;
            return Done(status);
        }

        public sealed override void Halt()
        {
            if (!running) return;
            running = false;
            OnHalt();
        }
    }
}
