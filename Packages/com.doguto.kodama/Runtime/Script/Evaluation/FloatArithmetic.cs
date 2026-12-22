namespace Kodama
{
    internal sealed class FloatArithmetic<TOperator> : ScriptFloatEvaluator where TOperator : struct, IFloatOperator
    {
        readonly ScriptFloatEvaluator left;
        readonly ScriptFloatEvaluator right;

        public FloatArithmetic(ScriptFloatEvaluator left, ScriptFloatEvaluator right)
        {
            this.left = left;
            this.right = right;
        }

        public override double Evaluate() => default(TOperator).Apply(left.Evaluate(), right.Evaluate());
    }
}
