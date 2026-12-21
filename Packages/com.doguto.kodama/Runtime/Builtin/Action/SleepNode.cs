namespace Kodama
{
    // XML では Sleep と Wait. Source Generator が作るものと同じ KodamaPorts・Bind を手で書く
    internal sealed class SleepNode : ActionNode
    {
        internal static readonly PortSchema[] KodamaPorts =
        {
            PortSchema.In<int>("milliseconds"),
        };

        In<int> milliseconds;
        double until;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
            milliseconds = portBinder.In<int>(0);
        }

        protected override void OnStart()
        {
            until = Context.Now + milliseconds.Value / 1000.0;
        }

        protected override Status OnTick() => Context.Now < until ? Status.Running : Status.Success;
    }
}
