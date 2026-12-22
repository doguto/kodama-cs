namespace Kodama
{
    // 子に入るときだけ条件を評価する. Otherwise は条件が偽のときの Status
    internal sealed class IrIf : IrNode
    {
        public readonly ScriptExpression Condition;
        public readonly Status Otherwise;
        public readonly IrNode Child;

        public IrIf(string name, Location location, ScriptExpression condition, Status otherwise, IrNode child) : base(name, location)
        {
            Condition = condition;
            Otherwise = otherwise;
            Child = child;
        }
    }
}
