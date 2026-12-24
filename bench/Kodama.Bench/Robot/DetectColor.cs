namespace Kodama.Bench
{
    // つかんでいるブロックの色を返す
    [KodamaNode("DetectColor")]
    sealed partial class DetectColor : SyncActionNode
    {
        [Port] Out<string> color;
        [KodamaInject] Robot robot;

        public override NodeResult Tick()
        {
            color.Set(robot.DetectColor());
            return Done(Status.Success);
        }
    }
}
