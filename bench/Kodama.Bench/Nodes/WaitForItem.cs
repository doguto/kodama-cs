namespace Kodama.Bench
{
    [KodamaNode("WaitForItem")]
    sealed partial class WaitForItem : ActionNode
    {
        [Port] In<long> visible;

        protected override Status OnTick() => visible.Value > 0 ? Status.Success : Status.Running;
    }
}
