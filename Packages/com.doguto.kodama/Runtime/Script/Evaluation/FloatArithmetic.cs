namespace Kodama
{
    internal sealed class FloatArithmetic<TOperator> : ScriptEvaluator<double> where TOperator : struct, IFloatOperator
    {
        readonly ScriptEvaluator<double> left;
        readonly ScriptEvaluator<double> right;

        public FloatArithmetic(ScriptEvaluator<double> left, ScriptEvaluator<double> right)
        {
            this.left = left;
            this.right = right;
        }

        public override double Evaluate() => default(TOperator).Apply(left.Evaluate(), right.Evaluate());
    }
}
