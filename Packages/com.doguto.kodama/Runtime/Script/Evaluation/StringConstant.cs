namespace Kodama
{
    // 状態を持たないので、全個体で 1 つを共有する
    internal sealed class StringConstant : ScriptStringEvaluator
    {
        readonly string value;

        public StringConstant(string value) => this.value = value;

        public override string Evaluate() => value;
    }
}
