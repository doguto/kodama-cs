namespace Kodama.Bench
{
    // goal へ ticks tick かけて移動する
    [KodamaNode("MoveTo")]
    sealed partial class MoveTo : ActionNode
    {
        [Port] In<string> goal;
        [Port] In<long> ticks;
        string target;
        long elapsed;

        protected override void OnStart()
        {
            target = goal.Value;
            elapsed = 0;
        }

        protected override Status OnTick() => ++elapsed >= ticks.Value ? Status.Success : Status.Running;
    }
}
