namespace Kodama
{
    // 代入を前から順に実行して Success
    internal sealed class ScriptNode : SyncActionNode
    {
        readonly ScriptAssigner[] assigners;

        internal ScriptNode(ScriptAssigner[] assigners) => this.assigners = assigners;

        public override NodeResult Tick()
        {
            foreach (var assigner in assigners)
            {
                assigner.Execute();
            }
            return Done(Status.Success);
        }
    }
}
