namespace Kodama
{
    // 子の実行中も毎 tick 条件を評価し、偽になれば子を Halt して otherwise で終わる.
    // 子が Success なら、条件が真の間 loopCount 回まで入り直す. loopCount が負なら無限
    internal sealed class WhileNode : DecoratorNode
    {
        readonly ScriptEvaluator<bool> condition;
        readonly Status otherwise;
        readonly int loopCount;
        int count;

        internal WhileNode(ScriptEvaluator<bool> condition, Status otherwise, int loopCount)
        {
            this.condition = condition;
            this.otherwise = otherwise;
            this.loopCount = loopCount;
        }

        public override NodeResult Tick()
        {
            if (!condition.Evaluate()) return (NodeResult)otherwise;
            count = 0;
            return EnterChild();
        }

        public override Status Check() => condition.Evaluate() ? Status.Running : otherwise;

        public override NodeResult Next(Status child)
        {
            if (child == Status.Failure) return NodeResult.Failure;
            count++;
            if (loopCount >= 0 && count >= loopCount) return NodeResult.Success;
            if (!condition.Evaluate()) return (NodeResult)otherwise;
            return EnterChild();
        }
    }
}
