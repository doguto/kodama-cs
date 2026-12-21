namespace Kodama
{
    internal sealed class ScriptFunctionCall : ScriptBooleanEvaluator
    {
        readonly ScriptFunction function;

        public ScriptFunctionCall(ScriptFunction function) => this.function = function;

        public override bool Evaluate() => function.Evaluate();
    }
}
