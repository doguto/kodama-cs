namespace Kodama
{
    // 状態を持たないので、全個体で 1 つを共有する
    internal sealed class FloatConstant : ScriptFloatEvaluator
    {
        readonly double value;

        public FloatConstant(double value) => this.value = value;

        public override double Evaluate() => value;
    }
}
