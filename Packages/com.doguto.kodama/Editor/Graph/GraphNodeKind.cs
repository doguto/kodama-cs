namespace Kodama.Editor
{
    internal enum GraphNodeKind
    {
        Control,
        Decorator,
        Action,
        SubTree,

        // 登録されていないノード. 名前の書き間違いか、C# のコンパイルエラー中
        Unknown,
    }
}
