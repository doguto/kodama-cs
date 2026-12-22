namespace Kodama
{
    internal sealed class BooleanOr : ScriptBooleanEvaluator
    {
        readonly ScriptBooleanEvaluator[] operands;

        public BooleanOr(ScriptBooleanEvaluator[] operands) => this.operands = operands;

        public override bool Evaluate()
        {
            foreach (var operand in operands)
            {
                if (operand.Evaluate()) return true;
            }
            return false;
        }
    }
}
