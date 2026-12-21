namespace Kodama
{
    // Location は演算子の位置
    internal sealed class ScriptUnary : ScriptExpression
    {
        public readonly ScriptUnaryOperator Operator;
        public readonly ScriptExpression Operand;

        public ScriptUnary(Location location, ScriptUnaryOperator @operator, ScriptExpression operand) : base(location)
        {
            Operator = @operator;
            Operand = operand;
        }
    }
}
