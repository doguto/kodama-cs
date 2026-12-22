namespace Kodama
{
    // a && b && c を 1 つのノードにし、左から短絡評価する. 2 項ずつの入れ子にすると項ごとに仮想呼び出しが 1 段増える
    internal sealed class BooleanAnd : ScriptEvaluator<bool>
    {
        readonly ScriptEvaluator<bool>[] operands;

        public BooleanAnd(ScriptEvaluator<bool>[] operands) => this.operands = operands;

        public override bool Evaluate()
        {
            foreach (var operand in operands)
            {
                if (!operand.Evaluate()) return false;
            }
            return true;
        }
    }
}
