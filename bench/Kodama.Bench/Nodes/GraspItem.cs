namespace Kodama.Bench
{
    // Retry を通るように、1 回おきに失敗する
    [KodamaNode("GraspItem")]
    sealed partial class GraspItem : SyncActionNode
    {
        [Port] Out<long> holding;
        long attempts;

        public override NodeResult Tick()
        {
            if (++attempts % 2 == 1) return Done(Status.Failure);
            holding.Set(1);
            return Done(Status.Success);
        }
    }
}
