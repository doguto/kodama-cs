namespace Kodama
{
    internal sealed class FloatNegate : ScriptEvaluator<double>
    {
        readonly ScriptEvaluator<double> operand;

        public FloatNegate(ScriptEvaluator<double> operand) => this.operand = operand;

        public override double Evaluate() => -operand.Evaluate();
    }
}
