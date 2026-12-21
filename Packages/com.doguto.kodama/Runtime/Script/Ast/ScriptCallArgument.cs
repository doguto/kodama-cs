namespace Kodama
{
    // 呼び出しの引数 1 つ. ポートの属性と同じく、キーかリテラル. Location は引数の名前の位置
    internal sealed class ScriptCallArgument
    {
        public readonly Location Location;
        public readonly string Port;
        public readonly bool IsKey;

        // キーの名前、またはリテラルを書かれたままの文字列. リテラルはポートの型が分かってから読む
        public readonly string Text;

        public ScriptCallArgument(Location location, string port, bool isKey, string text)
        {
            Location = location;
            Port = port;
            IsKey = isKey;
            Text = text;
        }
    }
}
