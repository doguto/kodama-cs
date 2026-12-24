namespace Kodama.Bench
{
    // 発射機に込めた玉を撃つ
    [KodamaNode("Shoot")]
    sealed partial class Shoot : SyncActionNode
    {
        [KodamaInject] Robot robot;

        public override NodeResult Tick()
        {
            robot.Shoot();
            return Done(Status.Success);
        }
    }
}
