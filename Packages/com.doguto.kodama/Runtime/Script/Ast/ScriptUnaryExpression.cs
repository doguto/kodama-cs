namespace Kodama
{
    // Location は演算子の位置
    internal sealed class ScriptUnaryExpression : ScriptExpression
    {
        public readonly ScriptUnaryOperator Operator;
        public readonly ScriptExpression Operand;

        public ScriptUnaryExpression(Location location, ScriptUnaryOperator @operator, ScriptExpression operand) : base(location)
        {
            Operator = @operator;
            Operand = operand;
        }
    }
}
