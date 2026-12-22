namespace Kodama
{
    internal sealed class BooleanTernary : ScriptBooleanEvaluator
    {
        readonly ScriptBooleanEvaluator condition;
        readonly ScriptBooleanEvaluator whenTrue;
        readonly ScriptBooleanEvaluator whenFalse;

        public BooleanTernary(ScriptBooleanEvaluator condition, ScriptBooleanEvaluator whenTrue, ScriptBooleanEvaluator whenFalse)
        {
            this.condition = condition;
            this.whenTrue = whenTrue;
            this.whenFalse = whenFalse;
        }

        public override bool Evaluate() => condition.Evaluate() ? whenTrue.Evaluate() : whenFalse.Evaluate();
    }
}
