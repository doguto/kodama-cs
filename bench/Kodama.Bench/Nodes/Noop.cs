namespace Kodama.Bench
{
    // すぐ終わる葉. 同じ tick のうちに次の葉へ進む
    [KodamaNode("Noop")]
    sealed partial class Noop : SyncActionNode
    {
        public static int Count;

        public override NodeResult Tick()
        {
            Count++;
            return Done(Status.Success);
        }
    }
}
