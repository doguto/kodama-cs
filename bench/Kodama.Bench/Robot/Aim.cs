namespace Kodama.Bench
{
    // 発射機を的へ向ける
    [KodamaNode("Aim")]
    sealed partial class Aim : ActionNode
    {
        [Port] In<long> target;
        [KodamaInject] Robot robot;
        long goalId;

        protected override void OnStart() => goalId = robot.Aim(target.Value);

        protected override Status OnTick() => robot.GetArmStatus(goalId);

        protected override void OnHalt() => robot.CancelArm(goalId);
    }
}
