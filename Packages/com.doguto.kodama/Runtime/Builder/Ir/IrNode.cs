namespace Kodama
{
    // Analyzer が作る、意味の検査を済ませたツリー. Optimizer と Generator はこれだけを扱う. 子は Optimizer が書き換える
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
