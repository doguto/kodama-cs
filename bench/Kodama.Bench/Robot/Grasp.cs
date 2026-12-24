namespace Kodama.Bench
{
    // 今いる場所の物をつかむ
    [KodamaNode("Grasp")]
    sealed partial class Grasp : SyncActionNode
    {
        [KodamaInject] Robot robot;

        public override NodeResult Tick() => Done(robot.Grasp() ? Status.Success : Status.Failure);
    }
}
