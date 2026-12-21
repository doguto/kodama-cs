namespace Kodama
{
    internal sealed class ScriptFloatLiteral : ScriptExpression
    {
        public readonly double Value;

        public ScriptFloatLiteral(Location location, double value) : base(location)
        {
            Value = value;
        }
    }
}
