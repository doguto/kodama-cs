namespace Kodama
{
    internal sealed class FloatComparison<TOperator> : ScriptEvaluator<bool> where TOperator : struct, INumericComparisonOperator
    {
        readonly ScriptEvaluator<double> left;
        readonly ScriptEvaluator<double> right;

        public FloatComparison(ScriptEvaluator<double> left, ScriptEvaluator<double> right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
