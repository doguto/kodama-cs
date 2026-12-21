namespace Kodama
{
    // condition ? whenTrue : whenFalse. Location は条件の先頭
    internal sealed class ScriptConditional : ScriptExpression
    {
        public readonly ScriptExpression Condition;
        public readonly ScriptExpression WhenTrue;
        public readonly ScriptExpression WhenFalse;

        public ScriptConditional(Location location, ScriptExpression condition, ScriptExpression whenTrue, ScriptExpression whenFalse) : base(location)
        {
            Condition = condition;
            WhenTrue = whenTrue;
            WhenFalse = whenFalse;
        }
    }
}
