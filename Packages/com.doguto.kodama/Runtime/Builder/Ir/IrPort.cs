namespace Kodama
{
    // 登録したノードの属性 1 つ. {key} ならキー、それ以外はリテラル
    internal readonly struct IrPort
    {
        public readonly string Name;
        public readonly bool IsKey;

        // キーの名前（波括弧なし）か、書かれたままのリテラル
        public readonly string Text;

        public IrPort(string name, bool isKey, string text)
        {
            Name = name;
            IsKey = isKey;
            Text = text;
        }
    }
}
