namespace Kodama
{
    internal sealed class AlwaysSuccessNode : SyncActionNode
    {
        public override NodeResult Tick() => NodeResult.Success;
    }
}
