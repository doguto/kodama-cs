using System.Collections.Generic;

namespace Kodama
{
    // Analyzer の解析 1 回で、すべてのツリーが共有するもの
    internal sealed class GlobalAnalyzerContext
    {
        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用
        public readonly bool Strict;

        // すべての定義ファイルの <Tree>. id はファイルをまたいで一意
        public readonly Dictionary<string, XmlElement> Definitions = new Dictionary<string, XmlElement>();

        // 解析を終えたツリー. SubTree が呼び出し先を解析すると加わり、2 回目からはこれを使う
        public readonly Dictionary<string, IrTree> Trees = new Dictionary<string, IrTree>();

        // 解析中のツリーの id. 再帰呼び出しを見つける
        public readonly List<string> CallStack = new List<string>();

        public GlobalAnalyzerContext(bool strict)
        {
            Strict = strict;
        }
    }
}
