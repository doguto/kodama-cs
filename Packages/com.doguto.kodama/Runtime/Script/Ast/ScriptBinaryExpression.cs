namespace Kodama
{
    // Location は演算子の位置
    internal sealed class ScriptBinaryExpression : ScriptExpression
    {
        public readonly ScriptBinaryOperator Operator;
        public readonly ScriptExpression Left;
        public readonly ScriptExpression Right;

        public ScriptBinaryExpression(Location location, ScriptBinaryOperator @operator, ScriptExpression left, ScriptExpression right) : base(location)
        {
            Operator = @operator;
            Left = left;
            Right = right;
        }
    }
}
