namespace Kodama.Bench
{
    // 入ったときに移動先を送り、着くのを待つ. 中断されたら取り消す
    [KodamaNode("NavigateTo")]
    sealed partial class NavigateTo : ActionNode
    {
        [Port] In<string> goal;
        [KodamaInject] Robot robot;
        long goalId;

        protected override void OnStart() => goalId = robot.Navigate(goal.Value);

        protected override Status OnTick() => robot.GetNavigationStatus(goalId);

        protected override void OnHalt() => robot.CancelNavigation(goalId);
    }
}
