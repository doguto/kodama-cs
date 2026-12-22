namespace Kodama
{
    internal sealed class BooleanEquality<TOperator> : ScriptEvaluator<bool> where TOperator : struct, IEqualityOperator
    {
        readonly ScriptEvaluator<bool> left;
        readonly ScriptEvaluator<bool> right;

        public BooleanEquality(ScriptEvaluator<bool> left, ScriptEvaluator<bool> right)
        {
            this.left = left;
            this.right = right;
        }

        public override bool Evaluate() => default(TOperator).Compare(left.Evaluate(), right.Evaluate());
    }
}
