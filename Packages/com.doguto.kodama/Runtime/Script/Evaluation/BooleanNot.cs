namespace Kodama
{
    internal sealed class BooleanNot : ScriptBooleanEvaluator
    {
        readonly ScriptBooleanEvaluator operand;

        public BooleanNot(ScriptBooleanEvaluator operand) => this.operand = operand;

        public override bool Evaluate() => !operand.Evaluate();
    }
}
