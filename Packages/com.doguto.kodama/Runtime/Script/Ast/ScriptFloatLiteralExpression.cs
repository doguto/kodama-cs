namespace Kodama
{
    internal sealed class ScriptFloatLiteralExpression : ScriptExpression
    {
        public readonly double Value;

        public ScriptFloatLiteralExpression(Location location, double value) : base(location)
        {
            Value = value;
        }
    }
}
