using System.Collections.Generic;

namespace Kodama.Editor
{
    // テキスト上の範囲を持つ要素. 編集すると範囲がずれるので、XmlTextDocument が変わるたびに作り直す
    internal sealed class XmlTextElement
    {
        public readonly string Name;

        // 根なら null
        public readonly XmlTextElement Parent;
        public readonly List<XmlTextAttribute> Attributes = new List<XmlTextAttribute>();
        public readonly List<XmlTextElement> Children = new List<XmlTextElement>();

        public readonly int Start;
        public int End;

        // 開始タグの '>' の次
        public int HeadEnd;

        // 終了タグの '<' の位置
        public int ContentEnd;

        // <A/> の形か
        public bool IsSelfClosing;

        // この要素に付いているコメントも含めた範囲. 移動や削除はこの範囲で行う
        public int UnitStart;
        public int UnitEnd;

        public XmlTextElement(string name, XmlTextElement parent, int start)
        {
            Name = name;
            Parent = parent;
            Start = start;
        }

        // 最後の属性の次. 属性がなければ名前の次
        public int AttributesEnd => Attributes.Count == 0 ? Start + 1 + Name.Length : Attributes[Attributes.Count - 1].End;

        // 無ければ null
        public XmlTextAttribute GetAttribute(string name) => Attributes.Find(attribute => attribute.Name == name);
    }
}
