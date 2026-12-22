namespace Kodama
{
    // long.MinValue は long.MinValue のまま
    internal sealed class IntegerNegate : ScriptEvaluator<long>
    {
        readonly ScriptEvaluator<long> operand;

        public IntegerNegate(ScriptEvaluator<long> operand) => this.operand = operand;

        public override long Evaluate() => unchecked(-operand.Evaluate());
    }
}
