namespace Kodama
{
    // condition ? whenTrue : whenFalse. Location は条件の先頭
    internal sealed class ScriptTernaryExpression : ScriptExpression
    {
        public readonly ScriptExpression Condition;
        public readonly ScriptExpression WhenTrue;
        public readonly ScriptExpression WhenFalse;

        public ScriptTernaryExpression(Location location, ScriptExpression condition, ScriptExpression whenTrue, ScriptExpression whenFalse) : base(location)
        {
            Condition = condition;
            WhenTrue = whenTrue;
            WhenFalse = whenFalse;
        }
    }
}
