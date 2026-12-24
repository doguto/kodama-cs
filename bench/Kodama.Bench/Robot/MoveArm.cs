namespace Kodama.Bench
{
    // アームを決まった姿勢にする
    [KodamaNode("MoveArm")]
    sealed partial class MoveArm : ActionNode
    {
        [Port] In<string> pose;
        [KodamaInject] Robot robot;
        long goalId;

        protected override void OnStart() => goalId = robot.MoveArm(pose.Value);

        protected override Status OnTick() => robot.GetArmStatus(goalId);

        protected override void OnHalt() => robot.CancelArm(goalId);
    }
}
