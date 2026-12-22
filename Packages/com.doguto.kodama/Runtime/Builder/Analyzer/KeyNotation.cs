namespace Kodama
{
    // 定義ファイルでのキーの書き方. {key} はキー、{@key} は根のキー
    internal static class KeyNotation
    {
        public static bool IsKey(string text) => text.Length >= 2 && text[0] == '{' && text[text.Length - 1] == '}';

        // 波括弧を外したキーの名前. IsKey であること
        public static string GetKeyName(string text) => text.Substring(1, text.Length - 2);

        public static bool IsRootKey(string name) => name.Length > 0 && name[0] == '@';

        // 根のキーなら @ を外す
        public static string StripRootMark(string name) => IsRootKey(name) ? name.Substring(1) : name;
    }
}
