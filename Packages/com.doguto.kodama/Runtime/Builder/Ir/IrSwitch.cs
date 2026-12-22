namespace Kodama
{
    // case ごとの条件を子に入るときだけ評価する. Children は case ごとの子と、最後に default
    internal sealed class IrSwitch : IrNode
    {
        public readonly ScriptExpression[] Cases;
        public readonly IrNode[] Children;

        public IrSwitch(string name, Location location, ScriptExpression[] cases, IrNode[] children) : base(name, location)
        {
            Cases = cases;
            Children = children;
        }
    }
}
