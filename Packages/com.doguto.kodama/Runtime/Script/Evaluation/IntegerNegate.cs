namespace Kodama
{
    // long.MinValue は long.MinValue のまま
    internal sealed class IntegerNegate : ScriptIntegerEvaluator
    {
        readonly ScriptIntegerEvaluator operand;

        public IntegerNegate(ScriptIntegerEvaluator operand) => this.operand = operand;

        public override long Evaluate() => unchecked(-operand.Evaluate());
    }
}
