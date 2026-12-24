namespace Kodama.Bench
{
    // センサの値が value になるまで待つ
    [KodamaNode("WaitFor")]
    sealed partial class WaitFor : ActionNode
    {
        [Port] In<bool> signal;
        [Port] In<bool> value = true;

        protected override Status OnTick() => signal.Value == value.Value ? Status.Success : Status.Running;
    }
}
