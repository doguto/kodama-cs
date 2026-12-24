namespace Kodama
{
    // いつも同じ結果を返す葉. Optimizer だけが作る
    internal sealed class IrConstant : IrNode
    {
        public readonly Status Status;

        public IrConstant(string name, Location location, Status status) : base(name, location)
        {
            Status = status;
        }
    }
}
