namespace Kodama
{
    internal sealed class BooleanEquality<TOperator> : ScriptBooleanEvaluator where TOperator : struct, IEqualityOperator
    {
        readonly ScriptBooleanEvaluator left;
        readonly ScriptBooleanEvaluator right;

        public BooleanEquality(ScriptBooleanEvaluator left, ScriptBooleanEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
