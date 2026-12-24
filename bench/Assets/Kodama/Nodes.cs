namespace Kodama.Bench
{
    [KodamaNode("Noop")]
    public sealed partial class Noop : SyncActionNode
    {
        [KodamaInject] Sink sink;

        public override NodeResult Tick()
        {
            sink.Value++;
            return Done(Status.Success);
        }
    }

    public sealed class Sink
    {
        public int Value;
    }

    [KodamaNode("Running")]
    public sealed partial class Running : ActionNode
    {
        protected override Status OnTick() => Status.Running;
    }

    [KodamaNode("Observe")]
    public sealed partial class Observe : ActionNode
    {
        [Port] In<int> value;
        [KodamaInject] Sink sink;

        protected override Status OnTick()
        {
            sink.Value += value.Value;
            return Status.Running;
        }
    }

    [KodamaNode("IsPositive")]
    public sealed partial class IsPositive : ScriptFunction
    {
        [Port] In<int> x;

        public override bool Evaluate() => x.Value > 0;
    }

    [KodamaNode("IsBatteryLow")]
    public sealed partial class IsBatteryLow : ScriptFunction
    {
        [Port] In<int> battery;
        [Port] In<int> threshold;

        public override bool Evaluate() => battery.Value < threshold.Value;
    }

    // goal へ ticks tick かけて移動する
    [KodamaNode("MoveTo")]
    public sealed partial class MoveTo : ActionNode
    {
        [Port] In<string> goal;
        [Port] In<int> ticks;
        string target;
        int elapsed;

        protected override void OnStart()
        {
            target = goal.Value;
            elapsed = 0;
        }

        protected override Status OnTick() => ++elapsed >= ticks.Value ? Status.Success : Status.Running;
    }

    [KodamaNode("WaitForItem")]
    public sealed partial class WaitForItem : ActionNode
    {
        [Port] In<int> visible;

        protected override Status OnTick() => visible.Value > 0 ? Status.Success : Status.Running;
    }

    // Retry を通るように、1 回おきに失敗する
    [KodamaNode("Grasp")]
    public sealed partial class Grasp : SyncActionNode
    {
        [Port] Out<int> holding;
        int attempts;

        public override NodeResult Tick()
        {
            if (++attempts % 2 == 1) return Done(Status.Failure);
            holding.Set(1);
            return Done(Status.Success);
        }
    }

    // battery が target になるまで charging を立てる. 電池を増やすのは DeliverySensors
    [KodamaNode("Charge")]
    public sealed partial class Charge : ActionNode
    {
        [Port] In<int> battery;
        [Port] In<int> target;
        [Port] Out<int> charging;

        protected override Status OnTick()
        {
            var isDone = battery.Value >= target.Value;
            charging.Set(isDone ? 0 : 1);
            return isDone ? Status.Success : Status.Running;
        }

        protected override void OnHalt() => charging.Set(0);
    }
}
