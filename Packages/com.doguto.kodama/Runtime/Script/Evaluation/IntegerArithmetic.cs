namespace Kodama
{
    // TOperator は struct なので、型ごとに特殊化されて演算がインライン化される
    internal sealed class IntegerArithmetic<TOperator> : ScriptEvaluator<long> where TOperator : struct, IIntegerOperator
    {
        readonly ScriptEvaluator<long> left;
        readonly ScriptEvaluator<long> right;

        public IntegerArithmetic(ScriptEvaluator<long> left, ScriptEvaluator<long> right)
        {
            this.left = left;
            this.right = right;
        }

        public override long Evaluate() => default(TOperator).Apply(left.Evaluate(), right.Evaluate());
    }
}
