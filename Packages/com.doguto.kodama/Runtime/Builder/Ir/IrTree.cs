namespace Kodama
{
    internal sealed class IrTree
    {
        public readonly IrNode Root;
        public readonly IrVariable[] Variables;

        public IrTree(IrNode root, IrVariable[] variables)
        {
            Root = root;
            Variables = variables;
        }
    }
}
