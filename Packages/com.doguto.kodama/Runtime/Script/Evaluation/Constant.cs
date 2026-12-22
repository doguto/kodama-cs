namespace Kodama
{
    // 状態を持たないので、全個体で 1 つを共有する
    internal sealed class Constant<T> : ScriptEvaluator<T>
    {
        readonly T value;

        public Constant(T value) => this.value = value;

        public override T Evaluate() => value;
    }
}
