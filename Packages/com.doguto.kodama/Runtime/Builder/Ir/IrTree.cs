using System.Collections.Generic;

namespace Kodama
{
    internal sealed class IrTree
    {
        public readonly IrNode Root;
        public readonly IrVariable[] Variables;
        public readonly Dictionary<string, IrKey> Keys;

        public IrTree(IrNode root, IrVariable[] variables, Dictionary<string, IrKey> keys)
        {
            Root = root;
            Variables = variables;
            Keys = keys;
        }
    }
}
