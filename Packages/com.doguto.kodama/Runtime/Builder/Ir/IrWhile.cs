namespace Kodama
{
    // 子が Running の間も毎 tick 条件を評価する. LoopCount が -1 なら無限
    internal sealed class IrWhile : IrNode
    {
        public readonly ScriptExpression Condition;
        public readonly Status Otherwise;
        public readonly int LoopCount;
        public readonly IrNode Child;

        public IrWhile(string name, Location location, ScriptExpression condition, Status otherwise, int loopCount, IrNode child) : base(name, location)
        {
            Condition = condition;
            Otherwise = otherwise;
            LoopCount = loopCount;
            Child = child;
        }
    }
}
