namespace Kodama.Tests
{
    sealed class RunnerAction : ActionNode
    {
        public static readonly PortSchema[] KodamaPorts = new PortSchema[0];

        RunnerProbe probe;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable) => probe = injectTable.Require<RunnerProbe>("RunnerAction", "probe");

        protected override void OnStart() => probe.Starts++;

        protected override Status OnTick()
        {
            probe.Ticks++;
            return probe.Result;
        }

        protected override void OnHalt() => probe.Halts++;
    }
}
