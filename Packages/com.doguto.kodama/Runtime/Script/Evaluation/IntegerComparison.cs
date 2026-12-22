namespace Kodama
{
    internal sealed class IntegerComparison<TOperator> : ScriptEvaluator<bool> where TOperator : struct, INumericComparisonOperator
    {
        readonly ScriptEvaluator<long> left;
        readonly ScriptEvaluator<long> right;

        public IntegerComparison(ScriptEvaluator<long> left, ScriptEvaluator<long> right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
