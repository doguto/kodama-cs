namespace Kodama
{
    internal sealed class IntegerComparison<TOperator> : ScriptBooleanEvaluator where TOperator : struct, INumericComparisonOperator
    {
        readonly ScriptIntegerEvaluator left;
        readonly ScriptIntegerEvaluator right;

        public IntegerComparison(ScriptIntegerEvaluator left, ScriptIntegerEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
