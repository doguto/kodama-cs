namespace Kodama.Bench
{
    [KodamaNode("Running")]
    sealed partial class Running : ActionNode
    {
        protected override Status OnTick() => Status.Running;
    }
}
