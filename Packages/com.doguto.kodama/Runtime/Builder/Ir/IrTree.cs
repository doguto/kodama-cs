using System.Collections.Generic;

namespace Kodama
{
    internal sealed class IrTree
    {
        public readonly IrNode Root;
        // 自分の <Variable> と、埋め込んだ SubTree のもの
        public readonly IrVariable[] Variables;
        // このツリー自身のキーと、SubTree の先から求められた根のキー（"@key"）. SubTree の呼び出し側には、呼び出し先のシグネチャになる
        public readonly Dictionary<string, IrKey> Signature;

        // Signature に、埋め込んだ SubTree のキーを加えたもの
        public readonly Dictionary<string, IrKey> Keys;

        public IrTree(IrNode root, IrVariable[] variables, Dictionary<string, IrKey> signature, Dictionary<string, IrKey> keys)
        {
            Root = root;
            Variables = variables;
            Signature = signature;
            Keys = keys;
        }
    }
}
