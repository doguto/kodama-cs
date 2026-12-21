namespace Kodama
{
    internal sealed class AlwaysFailureNode : SyncActionNode
    {
        public override NodeResult Tick() => Done(Status.Failure);
    }
}
