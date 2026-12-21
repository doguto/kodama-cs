namespace Kodama
{
    internal sealed class ScriptBooleanLiteral : ScriptExpression
    {
        public readonly bool Value;

        public ScriptBooleanLiteral(Location location, bool value) : base(location)
        {
            Value = value;
        }
    }
}
