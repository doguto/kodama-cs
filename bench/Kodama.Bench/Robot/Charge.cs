namespace Kodama.Bench
{
    // 充電を始め、電池が target になるまで待つ
    [KodamaNode("Charge")]
    sealed partial class Charge : ActionNode
    {
        [Port] In<long> battery;
        [Port] In<long> target;
        [KodamaInject] Robot robot;

        protected override void OnStart() => robot.SetCharging(true);

        protected override Status OnTick()
        {
            if (battery.Value < target.Value) return Status.Running;
            robot.SetCharging(false);
            return Status.Success;
        }

        protected override void OnHalt() => robot.SetCharging(false);
    }
}
