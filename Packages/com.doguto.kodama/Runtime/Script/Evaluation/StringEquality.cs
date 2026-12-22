namespace Kodama
{
    internal sealed class StringEquality<TOperator> : ScriptEvaluator<bool> where TOperator : struct, IEqualityOperator
    {
        readonly ScriptEvaluator<string> left;
        readonly ScriptEvaluator<string> right;

        public StringEquality(ScriptEvaluator<string> left, ScriptEvaluator<string> right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
