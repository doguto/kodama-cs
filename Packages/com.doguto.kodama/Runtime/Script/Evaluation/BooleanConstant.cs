namespace Kodama
{
    // 状態を持たないので、全個体で 1 つを共有する
    internal sealed class BooleanConstant : ScriptBooleanEvaluator
    {
        readonly bool value;

        public BooleanConstant(bool value) => this.value = value;

        public override bool Evaluate() => value;
    }
}
