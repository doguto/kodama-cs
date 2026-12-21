namespace Kodama
{
    internal sealed class ScriptStringLiteralExpression : ScriptExpression
    {
        public readonly string Value;

        public ScriptStringLiteralExpression(Location location, string value) : base(location)
        {
            Value = value;
        }
    }
}
