namespace Kodama
{
    // 状態を持たないので、全個体で 1 つを共有する
    internal sealed class IntegerConstant : ScriptIntegerEvaluator
    {
        readonly long value;

        public IntegerConstant(long value) => this.value = value;

        public override long Evaluate() => value;
    }
}
