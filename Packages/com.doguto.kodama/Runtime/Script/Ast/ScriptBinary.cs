namespace Kodama
{
    // Location は演算子の位置
    internal sealed class ScriptBinary : ScriptExpression
    {
        public readonly ScriptBinaryOperator Operator;
        public readonly ScriptExpression Left;
        public readonly ScriptExpression Right;

        public ScriptBinary(Location location, ScriptBinaryOperator @operator, ScriptExpression left, ScriptExpression right) : base(location)
        {
            Operator = @operator;
            Left = left;
            Right = right;
        }
    }
}
