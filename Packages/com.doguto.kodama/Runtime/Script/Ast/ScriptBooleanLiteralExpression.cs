namespace Kodama
{
    internal sealed class ScriptBooleanLiteralExpression : ScriptExpression
    {
        public readonly bool Value;

        public ScriptBooleanLiteralExpression(Location location, bool value) : base(location)
        {
            Value = value;
        }
    }
}
