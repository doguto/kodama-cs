namespace Kodama
{
    internal sealed class StringTernary : ScriptStringEvaluator
    {
        readonly ScriptBooleanEvaluator condition;
        readonly ScriptStringEvaluator whenTrue;
        readonly ScriptStringEvaluator whenFalse;

        public StringTernary(ScriptBooleanEvaluator condition, ScriptStringEvaluator whenTrue, ScriptStringEvaluator whenFalse)
        {
            this.condition = condition;
            this.whenTrue = whenTrue;
            this.whenFalse = whenFalse;
        }

        public override string Evaluate() => condition.Evaluate() ? whenTrue.Evaluate() : whenFalse.Evaluate();
    }
}
