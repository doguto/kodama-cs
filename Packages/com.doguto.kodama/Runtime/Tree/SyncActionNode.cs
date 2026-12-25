namespace Kodama
{
    // Tick は Running を返さないこと
    public abstract class SyncActionNode : Node
    {
        internal const string RunningMessage = "SyncActionNode cannot return Running";

        protected SyncActionNode() : base(false)
        {
        }
    }
}
