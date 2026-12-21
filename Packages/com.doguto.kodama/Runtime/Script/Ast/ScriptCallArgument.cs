namespace Kodama
{
    // Call の引数 1 つ. ポートの属性と同じく、キーかリテラル
    internal sealed class ScriptCallArgument
    {
        public string Port;
        public bool IsKey;

        // キーの名前、またはリテラルを書かれたままの文字列
        public string Text;

        public Location Location;
    }
}
