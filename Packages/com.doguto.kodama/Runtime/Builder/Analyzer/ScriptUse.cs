namespace Kodama
{
    // SubTree の引数でつないだ呼び出し側のキー. 呼び出し先では、スクリプトの型だけが決まっている
    internal readonly struct ScriptUse
    {
        public readonly string Name;
        public readonly ScriptType Type;

        // 呼び出し先が書き込む
        public readonly bool Written;

        public readonly Location Location;

        public ScriptUse(string name, ScriptType type, bool written, Location location)
        {
            Name = name;
            Type = type;
            Written = written;
            Location = location;
        }
    }
}
