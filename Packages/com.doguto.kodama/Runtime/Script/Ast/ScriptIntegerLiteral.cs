namespace Kodama
{
    internal sealed class ScriptIntegerLiteral : ScriptExpression
    {
        public readonly long Value;

        public ScriptIntegerLiteral(Location location, long value) : base(location)
        {
            Value = value;
        }
    }
}
