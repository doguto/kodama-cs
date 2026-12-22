namespace Kodama
{
    // Analyzer が作る、意味の検査を済ませたツリー. Optimizer と Generator はこれだけを扱う
    internal abstract class IrNode
    {
        // 要素名
        public readonly string Name;
        public readonly Location Location;

        private protected IrNode(string name, Location location)
        {
            Name = name;
            Location = location;
        }
    }
}
