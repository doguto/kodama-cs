namespace Kodama.Editor
{
    internal sealed class XmlTextAttribute
    {
        public readonly string Name;
        public readonly string Value;

        // 名前の先頭から、閉じる引用符の次まで
        public readonly int Start;
        public readonly int End;

        // Value の各文字のテキスト上の位置. 最後に、閉じる引用符の位置が 1 つ多く入る
        public readonly int[] ValuePositions;

        public XmlTextAttribute(string name, string value, int start, int end, int[] valuePositions)
        {
            Name = name;
            Value = value;
            Start = start;
            End = end;
            ValuePositions = valuePositions;
        }
    }
}
