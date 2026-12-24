namespace Kodama.Bench
{
    // battery が target になるまで charging を立てる. 電池を増やすのはベンチマーク側
    [KodamaNode("ChargeBattery")]
    sealed partial class ChargeBattery : ActionNode
    {
        [Port] In<long> battery;
        [Port] In<long> target;
        [Port] Out<long> charging;

        protected override Status OnTick()
        {
            var isCharged = battery.Value >= target.Value;
            charging.Set(isCharged ? 0 : 1);
            return isCharged ? Status.Success : Status.Running;
        }

        protected override void OnHalt() => charging.Set(0);
    }
}
