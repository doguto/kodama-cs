namespace Kodama
{
    internal sealed class AlwaysFailureNode : SyncActionNode
    {
        public override NodeResult Tick() => NodeResult.Failure;
    }
}
