namespace Kodama
{
    // 子に入るときだけ条件を評価する. 偽なら子に入らず otherwise で終わる
    internal sealed class IfNode : DecoratorNode
    {
        readonly ScriptEvaluator<bool> condition;
        readonly Status otherwise;

        internal IfNode(ScriptEvaluator<bool> condition, Status otherwise)
        {
            this.condition = condition;
            this.otherwise = otherwise;
        }

        public override NodeResult Tick() => condition.Evaluate() ? EnterChild() : (NodeResult)otherwise;
    }
}
