namespace Kodama.Bench
{
    // 移動先までラインに沿って走る
    [KodamaNode("LineTrace")]
    sealed partial class LineTrace : ActionNode
    {
        [Port] In<string> goal;
        [KodamaInject] Robot robot;
        long goalId;

        protected override void OnStart() => goalId = robot.Navigate(goal.Value);

        protected override Status OnTick() => robot.GetNavigationStatus(goalId);

        protected override void OnHalt() => robot.CancelNavigation(goalId);
    }
}
