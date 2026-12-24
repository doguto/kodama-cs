namespace Kodama.Bench
{
    // 光っている的を返す
    [KodamaNode("DetectTarget")]
    sealed partial class DetectTarget : SyncActionNode
    {
        [Port] Out<long> target;
        [KodamaInject] Robot robot;

        public override NodeResult Tick()
        {
            target.Set(robot.LitTarget);
            return Done(Status.Success);
        }
    }
}
