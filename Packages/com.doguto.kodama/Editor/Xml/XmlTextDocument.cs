using System;
using System.Collections.Generic;
using System.Text;

namespace Kodama.Editor
{
    // 編集できる定義ファイル. 編集のメソッドは元の文書を変えず、新しい文書を返す.
    // 変えた所のほかは、空白・改行・属性の順番・引用符・コメントを 1 文字も変えない
    internal sealed class XmlTextDocument
    {
        public readonly string Text;
        public readonly XmlTextElement Root;

        readonly string newLine;

        XmlTextDocument(string text, XmlTextElement root)
        {
            Text = text;
            Root = root;

            var lineEnd = text.IndexOf('\n');
            newLine = lineEnd > 0 && text[lineEnd - 1] == '\r' ? "\r\n" : "\n";
        }

        // 構文の誤りは、file の位置の付いた KodamaBuildException を投げる
        public static XmlTextDocument Parse(string text, string file)
        {
            XmlParser.Parse(text, file);
            return new XmlTextDocument(text, XmlRangeReader.Read(text));
        }

        // location を含む、いちばん内側の要素と属性. 属性の外なら attribute は null
        public XmlTextElement Find(Location location, out XmlTextAttribute attribute)
        {
            var position = 0;
            for (var line = 1; line < location.Line && position >= 0; line++)
            {
                position = Text.IndexOf('\n', position) + 1;
            }
            position += location.Column - 1;

            var element = Root;
            for (var child = element; child != null; child = element.Children.Find(item => item.Start <= position && position < item.End))
            {
                element = child;
            }
            attribute = element.Attributes.Find(item => item.Start <= position && position < item.End);
            return element;
        }

        public Location GetLocation(int position, string file)
        {
            var line = 1;
            for (var i = 0; i < position; i++)
            {
                if (Text[i] == '\n') line++;
            }
            return new Location(file, line, position - GetLineStart(position) + 1);
        }

        // 無ければ最後の属性の次に足す
        public XmlTextDocument SetAttribute(XmlTextElement element, string name, string value)
        {
            var attribute = element.GetAttribute(name);
            if (attribute != null) return SetValue(attribute, value);

            var separator = " ";
            var quote = '"';
            if (element.Attributes.Count != 0)
            {
                var last = element.Attributes[element.Attributes.Count - 1];
                if (StartsLine(last.Start)) separator = newLine + GetIndent(last.Start);
                quote = Text[last.End - 1];
            }
            return Replace(element.AttributesEnd, element.AttributesEnd, separator + name + "=" + quote + Escape(value, quote) + quote);
        }

        // 無ければ何もしない
        public XmlTextDocument RemoveAttribute(XmlTextElement element, string name)
        {
            var index = element.Attributes.FindIndex(attribute => attribute.Name == name);
            if (index < 0) return this;
            var start = index == 0 ? element.Start + 1 + element.Name.Length : element.Attributes[index - 1].End;
            return Replace(start, element.Attributes[index].End, "");
        }

        public XmlTextDocument Rename(XmlTextElement element, string name)
        {
            var text = Text;
            if (!element.IsSelfClosing) text = Splice(text, element.ContentEnd + 2, element.ContentEnd + 2 + element.Name.Length, name);
            return Create(Splice(text, element.Start + 1, element.Start + 1 + element.Name.Length, name));
        }

        // 要素と、付いているコメント. 1 行目のインデントを、すべての行から外してある
        public string GetFragment(XmlTextElement element)
            => Reindent(Text.Substring(element.UnitStart, element.UnitEnd - element.UnitStart), GetIndent(element.UnitStart), "");

        // fragment は 1 つの要素と、その前後のコメント
        public XmlTextDocument Insert(XmlTextElement parent, int index, string fragment)
        {
            fragment = fragment.Trim();
            if (parent.Children.Count == 0) return InsertOnlyChild(parent, fragment);

            var isLast = index == parent.Children.Count;
            var sibling = parent.Children[isLast ? index - 1 : index];
            var indent = GetIndent(sibling.UnitStart);
            fragment = Reindent(fragment, "", indent);

            var separator = "";
            if (StartsLine(sibling.UnitStart)) separator = newLine + indent;
            else if (Text[sibling.UnitStart - 1] == ' ') separator = " ";

            return isLast
                ? Replace(sibling.UnitEnd, sibling.UnitEnd, separator + fragment)
                : Replace(sibling.UnitStart, sibling.UnitStart, fragment + separator);
        }

        // 付いているコメントも消す
        public XmlTextDocument Remove(XmlTextElement element)
        {
            var start = element.UnitStart;
            var end = element.UnitEnd;
            var blankStart = start;
            while (blankStart > 0 && IsBlank(Text[blankStart - 1])) blankStart--;
            var blankEnd = end;
            while (blankEnd < Text.Length && IsBlank(Text[blankEnd])) blankEnd++;

            if (!StartsLine(start))
            {
                start = blankStart;
                if (blankStart == element.UnitStart) end = blankEnd;
            }
            else if (blankEnd < Text.Length && Text[blankEnd] == '\n')
            {
                start = blankStart;
                end = blankEnd + 1;

                // 前後が空行なら、空行が 2 つ続かないように片方も消す
                var nextLineEnd = Text.IndexOf('\n', end);
                if (nextLineEnd >= 0 && IsBlankLine(end) && start > 0 && IsBlankLine(GetLineStart(start - 1))) end = nextLineEnd + 1;
            }
            else
            {
                end = blankEnd;
            }
            return Replace(start, end, "");
        }

        // index は、element を抜いたあとの parent の中の順番
        public XmlTextDocument Move(XmlTextElement element, XmlTextElement parent, int index)
        {
            if (element.Parent == parent && parent.Children.IndexOf(element) == index) return this;

            // 抜くと位置がずれるので、根からの番号で親を引き直す
            var path = new List<int>();
            for (var current = parent; current.Parent != null; current = current.Parent)
            {
                if (current == element) throw new ArgumentException("cannot move an element into itself", nameof(parent));
                var siblings = current.Parent.Children;
                var position = siblings.IndexOf(current);
                if (current.Parent == element.Parent && siblings.IndexOf(element) < position) position--;
                path.Add(position);
            }

            var removed = Remove(element);
            var target = removed.Root;
            for (var i = path.Count - 1; i >= 0; i--)
            {
                target = target.Children[path[i]];
            }
            return removed.Insert(target, index, GetFragment(element));
        }

        XmlTextDocument SetValue(XmlTextAttribute attribute, string value)
        {
            // 変わった文字だけを差し替え、残りの &gt; などの書き方を保つ
            var old = attribute.Value;
            var prefix = 0;
            while (prefix < old.Length && prefix < value.Length && old[prefix] == value[prefix]) prefix++;
            var suffix = 0;
            while (suffix < old.Length - prefix && suffix < value.Length - prefix && old[old.Length - 1 - suffix] == value[value.Length - 1 - suffix]) suffix++;

            var changed = Escape(value.Substring(prefix, value.Length - prefix - suffix), Text[attribute.End - 1]);
            return Replace(attribute.ValuePositions[prefix], attribute.ValuePositions[old.Length - suffix], changed);
        }

        XmlTextDocument InsertOnlyChild(XmlTextElement parent, string fragment)
        {
            var indent = GetIndent(parent.Start);
            var childIndent = indent + (FindIndentUnit(Root) ?? "  ");
            var line = childIndent + Reindent(fragment, "", childIndent) + newLine;

            if (parent.IsSelfClosing) return Replace(parent.AttributesEnd, parent.End, ">" + newLine + line + indent + "</" + parent.Name + ">");
            if (StartsLine(parent.ContentEnd))
            {
                var lineStart = GetLineStart(parent.ContentEnd);
                return Replace(lineStart, lineStart, line);
            }

            var contentEnd = parent.ContentEnd;
            while (IsBlank(Text[contentEnd - 1])) contentEnd--;
            return Replace(contentEnd, parent.ContentEnd, newLine + line + indent);
        }

        // 1 段分のインデント. 改行して書かれた子がなければ null
        string FindIndentUnit(XmlTextElement element)
        {
            var indent = GetIndent(element.Start);
            foreach (var child in element.Children)
            {
                var childIndent = GetIndent(child.Start);
                if (StartsLine(child.Start) && childIndent.Length > indent.Length && childIndent.StartsWith(indent, StringComparison.Ordinal))
                {
                    return childIndent.Substring(indent.Length);
                }

                var unit = FindIndentUnit(child);
                if (unit != null) return unit;
            }
            return null;
        }

        // 2 行目からのインデントを付け替える. 属性の値の中の改行は、値が変わってしまうので触らない
        string Reindent(string fragment, string from, string to)
        {
            var values = new List<XmlTextAttribute>();
            CollectAttributes(XmlRangeReader.Read(fragment), values);

            var result = new StringBuilder();
            var position = 0;
            for (var lineEnd = fragment.IndexOf('\n'); lineEnd >= 0; lineEnd = fragment.IndexOf('\n', position))
            {
                if (values.Exists(value => value.Start < lineEnd && lineEnd < value.End))
                {
                    result.Append(fragment, position, lineEnd + 1 - position);
                    position = lineEnd + 1;
                    continue;
                }

                var contentEnd = lineEnd > position && fragment[lineEnd - 1] == '\r' ? lineEnd - 1 : lineEnd;
                result.Append(fragment, position, contentEnd - position).Append(newLine);
                position = lineEnd + 1;
                if (string.CompareOrdinal(fragment, position, from, 0, from.Length) == 0) position += from.Length;
                if (fragment[position] != '\r' && fragment[position] != '\n') result.Append(to);
            }
            return result.Append(fragment, position, fragment.Length - position).ToString();
        }

        static void CollectAttributes(XmlTextElement element, List<XmlTextAttribute> attributes)
        {
            attributes.AddRange(element.Attributes);
            foreach (var child in element.Children)
            {
                CollectAttributes(child, attributes);
            }
        }

        int GetLineStart(int position) => position == 0 ? 0 : Text.LastIndexOf('\n', position - 1) + 1;

        bool IsBlankLine(int lineStart)
        {
            while (lineStart < Text.Length && IsBlank(Text[lineStart])) lineStart++;
            return lineStart < Text.Length && Text[lineStart] == '\n';
        }

        // position がある行のインデント
        string GetIndent(int position)
        {
            var start = GetLineStart(position);
            var end = start;
            while (end < position && IsBlank(Text[end])) end++;
            return Text.Substring(start, end - start);
        }

        // 行の中で、position の前が空白だけか
        bool StartsLine(int position) => GetLineStart(position) + GetIndent(position).Length == position;

        XmlTextDocument Replace(int start, int end, string replacement) => Create(Splice(Text, start, end, replacement));

        static string Splice(string text, int start, int end, string replacement) => text.Substring(0, start) + replacement + text.Substring(end);

        // 位置は編集後のテキストのものなので、誤りがあってもファイル名は付けない
        static XmlTextDocument Create(string text) => Parse(text, "");

        static string Escape(string value, char quote)
        {
            value = value.Replace("&", "&amp;").Replace("<", "&lt;");
            return quote == '"' ? value.Replace("\"", "&quot;") : value.Replace("'", "&apos;");
        }

        static bool IsBlank(char character) => character == ' ' || character == '\t' || character == '\r';
    }
}
