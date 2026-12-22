namespace Kodama
{
    internal sealed class FloatTernary : ScriptFloatEvaluator
    {
        readonly ScriptBooleanEvaluator condition;
        readonly ScriptFloatEvaluator whenTrue;
        readonly ScriptFloatEvaluator whenFalse;

        public FloatTernary(ScriptBooleanEvaluator condition, ScriptFloatEvaluator whenTrue, ScriptFloatEvaluator whenFalse)
        {
            this.condition = condition;
            this.whenTrue = whenTrue;
            this.whenFalse = whenFalse;
        }

        public override double Evaluate() => condition.Evaluate() ? whenTrue.Evaluate() : whenFalse.Evaluate();
    }
}
