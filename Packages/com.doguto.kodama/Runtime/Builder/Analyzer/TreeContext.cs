namespace Kodama
{
    // ツリー 1 本を解析するあいだ、各 Analyzer が共有するもの
    internal sealed class TreeContext
    {
        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用
        public readonly bool Strict;

        public TreeContext(bool strict)
        {
            Strict = strict;
        }
    }
}
