namespace Kodama
{
    internal sealed class BooleanNot : ScriptEvaluator<bool>
    {
        readonly ScriptEvaluator<bool> operand;

        public BooleanNot(ScriptEvaluator<bool> operand) => this.operand = operand;

        public override bool Evaluate() => !operand.Evaluate();
    }
}
