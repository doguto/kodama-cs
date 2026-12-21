namespace Kodama
{
    internal sealed class FloatComparison<TOperator> : ScriptBooleanEvaluator where TOperator : struct, INumericComparisonOperator
    {
        readonly ScriptFloatEvaluator left;
        readonly ScriptFloatEvaluator right;

        public FloatComparison(ScriptFloatEvaluator left, ScriptFloatEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
