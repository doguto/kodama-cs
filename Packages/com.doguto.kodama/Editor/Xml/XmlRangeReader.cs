using System.Collections.Generic;
using System.Text;

namespace Kodama.Editor
{
    // 要素と属性のテキスト上の範囲を読む. 誤りの検査は XmlParser に任せ、正しいテキストだけを受け取る.
    //
    // コメントは次のように要素に付ける
    // - 要素のすぐ前のコメントは、その要素のもの. 空行で離れていれば、どの要素にも付けない
    // - 行の終わりのコメントは、同じ行の前の要素のもの
    internal sealed class XmlRangeReader
    {
        readonly string text;
        int position;

        XmlRangeReader(string text) => this.text = text;

        public static XmlTextElement Read(string text) => new XmlRangeReader(text).ReadSiblings(null)[0];

        // parent の終了タグか、テキストの終わりまで
        List<XmlTextElement> ReadSiblings(XmlTextElement parent)
        {
            var siblings = parent == null ? new List<XmlTextElement>() : parent.Children;

            // 次の要素に付くコメントの先頭. 無ければ -1
            var commentStart = -1;

            // 前にあるのが、タグか、タグと同じ行の終わりのコメントか
            var followsTag = parent != null;

            while (true)
            {
                var newLines = SkipWhitespace();
                if (newLines > 1) commentStart = -1;
                if (position == text.Length || Starts("</")) return siblings;

                var start = position;
                if (Starts("<!--"))
                {
                    SkipPast("-->");
                    if (followsTag && newLines == 0 && IsLineEnd(position))
                    {
                        if (siblings.Count != 0) siblings[siblings.Count - 1].UnitEnd = position;
                        continue;
                    }

                    followsTag = false;
                    if (commentStart < 0) commentStart = start;
                    continue;
                }

                if (Starts("<?") || Starts("<!"))
                {
                    SkipPast(Starts("<?") ? "?>" : ">");
                    commentStart = -1;
                    followsTag = false;
                    continue;
                }

                var element = ReadElement(parent);
                element.UnitStart = commentStart < 0 ? start : commentStart;
                element.UnitEnd = element.End;
                siblings.Add(element);
                commentStart = -1;
                followsTag = true;
            }
        }

        XmlTextElement ReadElement(XmlTextElement parent)
        {
            var start = position++;
            var element = new XmlTextElement(ReadName(), parent, start);
            while (true)
            {
                SkipWhitespace();
                if (Starts("/>"))
                {
                    position += 2;
                    element.IsSelfClosing = true;
                    element.HeadEnd = element.ContentEnd = element.End = position;
                    return element;
                }
                if (text[position] == '>') break;
                element.Attributes.Add(ReadAttribute());
            }

            element.HeadEnd = ++position;
            ReadSiblings(element);
            element.ContentEnd = position;
            SkipPast(">");
            element.End = position;
            return element;
        }

        XmlTextAttribute ReadAttribute()
        {
            var start = position;
            var name = ReadName();
            SkipPast("=");
            SkipWhitespace();
            var quote = text[position++];

            var value = new StringBuilder();
            var positions = new List<int>();
            while (text[position] != quote)
            {
                positions.Add(position);
                value.Append(ReadCharacter());
            }
            positions.Add(position++);
            return new XmlTextAttribute(name, value.ToString(), start, position, positions.ToArray());
        }

        char ReadCharacter()
        {
            if (text[position] != '&') return text[position++];

            var start = position;
            SkipPast(";");
            switch (text.Substring(start, position - start))
            {
                case "&lt;": return '<';
                case "&gt;": return '>';
                case "&quot;": return '"';
                case "&apos;": return '\'';
                default: return '&';
            }
        }

        string ReadName()
        {
            var start = position;
            while (!IsWhitespace(text[position]) && text[position] != '=' && text[position] != '>' && text[position] != '/')
            {
                position++;
            }
            return text.Substring(start, position - start);
        }

        // 読み飛ばした改行の数を返す
        int SkipWhitespace()
        {
            var newLines = 0;
            for (; position < text.Length && IsWhitespace(text[position]); position++)
            {
                if (text[position] == '\n') newLines++;
            }
            return newLines;
        }

        void SkipPast(string end) => position = text.IndexOf(end, position, System.StringComparison.Ordinal) + end.Length;

        bool Starts(string prefix) => string.CompareOrdinal(text, position, prefix, 0, prefix.Length) == 0;

        bool IsLineEnd(int index)
        {
            while (index < text.Length && text[index] != '\n')
            {
                if (!IsWhitespace(text[index])) return false;
                index++;
            }
            return true;
        }

        static bool IsWhitespace(char character) => character == ' ' || character == '\t' || character == '\n' || character == '\r';
    }
}
