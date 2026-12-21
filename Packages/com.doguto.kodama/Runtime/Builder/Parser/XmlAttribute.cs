namespace Kodama
{
    internal readonly struct XmlAttribute
    {
        public readonly string Name;
        public readonly string Value;

        // Value の各文字の元の位置. スクリプトのエラー位置を元ファイルに戻すため
        public readonly Location[] ValuePositions;

        public XmlAttribute(string name, string value, Location[] valuePositions)
        {
            Name = name;
            Value = value;
            ValuePositions = valuePositions;
        }
    }
}
