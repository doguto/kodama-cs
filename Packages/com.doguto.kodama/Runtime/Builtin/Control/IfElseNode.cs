namespace Kodama
{
    // 子に入るときだけ条件を評価する. 子は真のときと偽のときの 2 つ
    internal sealed class IfElseNode : ControlNode
    {
        readonly ScriptEvaluator<bool> condition;

        internal IfElseNode(ScriptEvaluator<bool> condition) => this.condition = condition;

        public override NodeResult Tick() => EnterChild(condition.Evaluate() ? 0 : 1);
    }
}
