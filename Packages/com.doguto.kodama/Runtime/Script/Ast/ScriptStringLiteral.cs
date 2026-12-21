namespace Kodama
{
    internal sealed class ScriptStringLiteral : ScriptExpression
    {
        public readonly string Value;

        public ScriptStringLiteral(Location location, string value) : base(location)
        {
            Value = value;
        }
    }
}
