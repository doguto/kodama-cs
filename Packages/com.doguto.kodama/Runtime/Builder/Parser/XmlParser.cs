using System.Collections.Generic;
using System.Text;

namespace Kodama
{
    // ツリー定義に必要な分だけの XML: 要素・属性・コメント・<?...?>・<!...>. テキストは空白のみ許す.
    // 構文エラーは "file:line:column: ..." の KodamaBuildException を投げる
    internal sealed class XmlParser
    {
        static readonly (string, char)[] entities = { ("&lt;", '<'), ("&gt;", '>'), ("&amp;", '&'), ("&quot;", '"'), ("&apos;", '\'') };

        readonly string text;
        readonly string file;
        readonly StringBuilder value = new StringBuilder();
        readonly List<Location> valuePositions = new List<Location>();
        int position;
        int line = 1;
        int column = 1;

        XmlParser(string text, string file)
        {
            this.text = text;
            this.file = file;
        }

        public static XmlElement Parse(string text, string file)
        {
            var parser = new XmlParser(text, file);
            parser.SkipMisc();
            if (parser.AtEnd) throw parser.Fail("empty document");

            var root = parser.ReadElement();

            parser.SkipMisc();
            if (!parser.AtEnd) throw parser.Fail("unexpected content after root element");
            return root;
        }

        Location Here => new Location(file, line, column);

        KodamaBuildException Fail(string message) => new KodamaBuildException(Here, message);

        KodamaBuildException Fail(int failLine, int failColumn, string message) => new KodamaBuildException(new Location(file, failLine, failColumn), message);

        bool AtEnd => position >= text.Length;

        char Peek => AtEnd ? '\0' : text[position];

        bool Starts(string prefix) => string.CompareOrdinal(text, position, prefix, 0, prefix.Length) == 0;

        void Advance(int count = 1)
        {
            for (var step = 0; step < count && !AtEnd; step++, position++)
            {
                if (text[position] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }
        }

        void SkipWhitespace()
        {
            while (!AtEnd && (Peek == ' ' || Peek == '\t' || Peek == '\n' || Peek == '\r'))
            {
                Advance();
            }
        }

        void SkipUntil(string end, string what)
        {
            while (!AtEnd && !Starts(end))
            {
                Advance();
            }

            if (AtEnd) throw Fail("unterminated " + what);
            Advance(end.Length);
        }

        // 空白・コメント・<?...?>・<!DOCTYPE ...>
        void SkipMisc()
        {
            while (true)
            {
                SkipWhitespace();
                if (Starts("<!--")) SkipUntil("-->", "comment");
                else if (Starts("<?")) SkipUntil("?>", "processing instruction");
                else if (Starts("<!")) SkipUntil(">", "declaration");
                else return;
            }
        }

        static bool IsNameCharacter(char character) =>
            (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9') ||
            character == '_' || character == '-' || character == '.' || character == ':';

        string ReadName()
        {
            var begin = position;
            while (!AtEnd && IsNameCharacter(Peek))
            {
                Advance();
            }

            if (begin == position) throw Fail("expected a name");
            return text.Substring(begin, position - begin);
        }

        char ReadEntity()
        {
            foreach (var (escape, character) in entities)
            {
                if (!Starts(escape)) continue;
                Advance(escape.Length);
                return character;
            }

            throw Fail("unknown entity");
        }

        XmlElement ReadElement()
        {
            if (Peek != '<') throw Fail("expected '<'");
            var location = Here;
            Advance();
            var element = new XmlElement(ReadName(), location);

            while (true)
            {
                SkipWhitespace();
                if (Starts("/>"))
                {
                    Advance(2);
                    return element;
                }

                if (Peek == '>')
                {
                    Advance();
                    break;
                }

                var nameLine = line;
                var nameColumn = column;
                var name = ReadName();

                SkipWhitespace();
                if (Peek != '=') throw Fail("expected '=' after attribute '" + name + "'");
                Advance();
                SkipWhitespace();

                var quote = Peek;
                if (quote != '"' && quote != '\'') throw Fail("expected quoted attribute value");
                Advance();

                value.Clear();
                valuePositions.Clear();
                while (!AtEnd && Peek != quote)
                {
                    if (Peek == '<') throw Fail("'<' in attribute value");
                    valuePositions.Add(Here);
                    if (Peek == '&')
                    {
                        value.Append(ReadEntity());
                    }
                    else
                    {
                        value.Append(Peek);
                        Advance();
                    }
                }

                if (AtEnd) throw Fail("unterminated attribute value");
                Advance();

                if (element.GetAttributeValue(name) != null) throw Fail(nameLine, nameColumn, "duplicate attribute '" + name + "'");
                element.Attributes.Add(new XmlAttribute(name, value.ToString(), valuePositions.ToArray()));
            }

            while (true)
            {
                SkipMisc();
                if (AtEnd) throw Fail("unclosed element <" + element.Name + ">");

                if (Starts("</"))
                {
                    var closingLine = line;
                    var closingColumn = column;
                    Advance(2);

                    var closingName = ReadName();
                    if (closingName != element.Name)
                    {
                        throw Fail(closingLine, closingColumn, "mismatched closing tag </" + closingName + ">, expected </" + element.Name + ">");
                    }

                    SkipWhitespace();
                    if (Peek != '>') throw Fail("expected '>'");
                    Advance();
                    return element;
                }

                if (Peek != '<') throw Fail("unexpected text");
                element.Children.Add(ReadElement());
            }
        }
    }
}
