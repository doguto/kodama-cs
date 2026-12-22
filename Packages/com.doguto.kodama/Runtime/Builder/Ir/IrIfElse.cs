namespace Kodama
{
    // 条件を子に入るときだけ評価し、真なら WhenTrue、偽なら WhenFalse
    internal sealed class IrIfElse : IrNode
    {
        public readonly ScriptExpression Condition;
        public readonly IrNode WhenTrue;
        public readonly IrNode WhenFalse;

        public IrIfElse(string name, Location location, ScriptExpression condition, IrNode whenTrue, IrNode whenFalse) : base(name, location)
        {
            Condition = condition;
            WhenTrue = whenTrue;
            WhenFalse = whenFalse;
        }
    }
}
