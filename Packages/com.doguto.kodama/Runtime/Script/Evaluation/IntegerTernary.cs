namespace Kodama
{
    internal sealed class IntegerTernary : ScriptIntegerEvaluator
    {
        readonly ScriptBooleanEvaluator condition;
        readonly ScriptIntegerEvaluator whenTrue;
        readonly ScriptIntegerEvaluator whenFalse;

        public IntegerTernary(ScriptBooleanEvaluator condition, ScriptIntegerEvaluator whenTrue, ScriptIntegerEvaluator whenFalse)
        {
            this.condition = condition;
            this.whenTrue = whenTrue;
            this.whenFalse = whenFalse;
        }

        public override long Evaluate() => condition.Evaluate() ? whenTrue.Evaluate() : whenFalse.Evaluate();
    }
}
