namespace Kodama
{
    internal sealed class FloatNegate : ScriptFloatEvaluator
    {
        readonly ScriptFloatEvaluator operand;

        public FloatNegate(ScriptFloatEvaluator operand) => this.operand = operand;

        public override double Evaluate() => -operand.Evaluate();
    }
}
