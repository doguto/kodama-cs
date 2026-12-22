namespace Kodama
{
    internal sealed class IntegerToFloat : ScriptEvaluator<double>
    {
        readonly ScriptEvaluator<long> operand;

        public IntegerToFloat(ScriptEvaluator<long> operand) => this.operand = operand;

        public override double Evaluate() => operand.Evaluate();
    }
}
