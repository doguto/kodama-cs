namespace Kodama
{
    internal sealed class Ternary<T> : ScriptEvaluator<T>
    {
        readonly ScriptEvaluator<bool> condition;
        readonly ScriptEvaluator<T> whenTrue;
        readonly ScriptEvaluator<T> whenFalse;

        public Ternary(ScriptEvaluator<bool> condition, ScriptEvaluator<T> whenTrue, ScriptEvaluator<T> whenFalse)
        {
            this.condition = condition;
            this.whenTrue = whenTrue;
            this.whenFalse = whenFalse;
        }

        public override T Evaluate() => condition.Evaluate() ? whenTrue.Evaluate() : whenFalse.Evaluate();
    }
}
