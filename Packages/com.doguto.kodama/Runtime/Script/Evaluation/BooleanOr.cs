namespace Kodama
{
    internal sealed class BooleanOr : ScriptEvaluator<bool>
    {
        readonly ScriptEvaluator<bool>[] operands;

        public BooleanOr(ScriptEvaluator<bool>[] operands) => this.operands = operands;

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
