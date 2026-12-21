namespace Kodama
{
    internal sealed class IntegerToFloat : ScriptFloatEvaluator
    {
        readonly ScriptIntegerEvaluator operand;

        public IntegerToFloat(ScriptIntegerEvaluator operand) => this.operand = operand;

        public override double Evaluate() => operand.Evaluate();
    }
}
