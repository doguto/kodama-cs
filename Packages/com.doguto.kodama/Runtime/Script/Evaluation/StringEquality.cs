namespace Kodama
{
    internal sealed class StringEquality<TOperator> : ScriptBooleanEvaluator where TOperator : struct, IEqualityOperator
    {
        readonly ScriptStringEvaluator left;
        readonly ScriptStringEvaluator right;

        public StringEquality(ScriptStringEvaluator left, ScriptStringEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
