namespace Kodama
{
    // 子に入るときだけ case の条件を前から評価し、最初に真になった case の子に入る. 子は case ごとの子と、最後に default
    internal sealed class SwitchNode : ControlNode
    {
        readonly ScriptEvaluator<bool>[] cases;

        internal SwitchNode(ScriptEvaluator<bool>[] cases) => this.cases = cases;

        public override NodeResult Tick()
        {
            for (var position = 0; position < cases.Length; position++)
            {
                if (cases[position].Evaluate()) return EnterChild(position);
            }
            return EnterChild(cases.Length);
        }
    }
}
