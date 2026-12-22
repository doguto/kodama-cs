namespace Kodama
{
    // TOperator は struct なので、型ごとに特殊化されて演算がインライン化される
    internal sealed class IntegerArithmetic<TOperator> : ScriptIntegerEvaluator where TOperator : struct, IIntegerOperator
    {
        readonly ScriptIntegerEvaluator left;
        readonly ScriptIntegerEvaluator right;

        public IntegerArithmetic(ScriptIntegerEvaluator left, ScriptIntegerEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override long Evaluate() => default(TOperator).Apply(left.Evaluate(), right.Evaluate());
    }
}
