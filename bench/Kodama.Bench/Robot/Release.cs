namespace Kodama.Bench
{
    // つかんでいる物を置く
    [KodamaNode("Release")]
    sealed partial class Release : SyncActionNode
    {
        [KodamaInject] Robot robot;

        public override NodeResult Tick()
        {
            robot.Release();
            return Done(Status.Success);
        }
    }
}
