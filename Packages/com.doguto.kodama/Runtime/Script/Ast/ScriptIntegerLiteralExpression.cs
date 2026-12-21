namespace Kodama
{
    internal sealed class ScriptIntegerLiteralExpression : ScriptExpression
    {
        public readonly long Value;

        public ScriptIntegerLiteralExpression(Location location, long value) : base(location)
        {
            Value = value;
        }
    }
}
