using System.Globalization;

namespace Kodama
{
    internal enum ScriptTokenKind : byte
    {
        End,
        Identifier,
        Integer,
        Float,
        String,
        True,
        False,
        Punctuation,
    }

    internal struct ScriptToken
    {
        public ScriptTokenKind Kind;
        public string Text;
        public long Integer;
        public double Number;

        // text の中の位置
        public int At;
    }

    // text[index] の元ファイル上の位置が positions[index]. positions が null なら 1 行目の index + 1 列とみなす
    internal sealed class ScriptLexer
    {
        static readonly string[] punctuations =
        {
            ":=", "+=", "-=", "*=", "/=", "==", "!=", "<=", ">=", "&&", "||",
            "=", "+", "-", "*", "/", "%", "<", ">", "!", "?", ":",
            "(", ")", ";", ",",
        };

        readonly string text;
        readonly string file;
        readonly Location[] positions;
        int position;

        public ScriptToken Token;

        public ScriptLexer(string text, string file, Location[] positions)
        {
            this.text = text;
            this.file = file;
            this.positions = positions;
            Next();
        }

        public bool Is(string punctuation) => Token.Kind == ScriptTokenKind.Punctuation && Token.Text == punctuation;

        // 末尾より後ろは、最後の文字の位置から列を進める
        public Location GetLocation(int at)
        {
            if (positions == null || positions.Length == 0) return new Location(file, 1, at + 1);
            if (at < positions.Length) return positions[at];

            var last = positions[positions.Length - 1];
            return new Location(last.File, last.Line, last.Column + at - positions.Length + 1);
        }

        public KodamaBuildException Fail(int at, string message) => new KodamaBuildException(GetLocation(at), message);

        public void Next()
        {
            while (position < text.Length && IsWhitespace(text[position]))
            {
                position++;
            }

            Token = new ScriptToken { At = position };
            if (position >= text.Length) return;

            var character = text[position];
            if (IdentifierStartsAt(position))
            {
                ReadIdentifier();
                return;
            }

            if (IsDigit(character) || (character == '.' && DigitAt(position + 1)))
            {
                ReadNumber();
                return;
            }

            if (character == '\'' || character == '"')
            {
                ReadString(character);
                return;
            }

            foreach (var punctuation in punctuations)
            {
                if (string.CompareOrdinal(text, position, punctuation, 0, punctuation.Length) != 0) continue;
                Token.Kind = ScriptTokenKind.Punctuation;
                Token.Text = punctuation;
                position += punctuation.Length;
                return;
            }

            throw Fail(position, "unexpected character '" + character + "'");
        }

        static bool IsWhitespace(char character) => character == ' ' || character == '\t' || character == '\n' || character == '\r';

        static bool IsDigit(char character) => character >= '0' && character <= '9';

        static bool IsIdentifierStart(char character) =>
            (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || character == '_' || character == '@';

        static bool IsIdentifierCharacter(char character) => IsIdentifierStart(character) || IsDigit(character);

        bool DigitAt(int at) => at < text.Length && IsDigit(text[at]);

        // '@' は直後に識別子が続くときだけ識別子の先頭になる
        bool IdentifierStartsAt(int at)
        {
            var character = text[at];
            if (!IsIdentifierStart(character)) return false;
            if (character != '@') return true;
            return at + 1 < text.Length && IsIdentifierCharacter(text[at + 1]) && text[at + 1] != '@';
        }

        void ReadIdentifier()
        {
            var begin = position;
            while (position < text.Length && IsIdentifierCharacter(text[position]))
            {
                position++;
            }

            Token.Text = text.Substring(begin, position - begin);
            Token.Kind = Token.Text == "true" ? ScriptTokenKind.True : Token.Text == "false" ? ScriptTokenKind.False : ScriptTokenKind.Identifier;
        }

        void ReadNumber()
        {
            var begin = position;
            var real = false;
            while (DigitAt(position))
            {
                position++;
            }

            if (position < text.Length && text[position] == '.')
            {
                real = true;
                position++;
                while (DigitAt(position))
                {
                    position++;
                }
            }

            if (position < text.Length && (text[position] == 'e' || text[position] == 'E'))
            {
                real = true;
                position++;
                if (position < text.Length && (text[position] == '+' || text[position] == '-')) position++;

                var exponentBegin = position;
                while (DigitAt(position))
                {
                    position++;
                }

                if (exponentBegin == position) throw Fail(begin, "bad number");
            }

            if (position < text.Length && IsIdentifierCharacter(text[position])) throw Fail(begin, "bad number");

            Token.Text = text.Substring(begin, position - begin);
            if (real)
            {
                // .NET Framework（Mono）は範囲外で失敗し、.NET Core は無限大を返す. どちらでもエラーにそろえる
                if (!double.TryParse(Token.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out Token.Number) || double.IsInfinity(Token.Number))
                {
                    throw Fail(begin, "float out of range");
                }

                Token.Kind = ScriptTokenKind.Float;
            }
            else
            {
                if (!long.TryParse(Token.Text, NumberStyles.None, CultureInfo.InvariantCulture, out Token.Integer)) throw Fail(begin, "integer out of range");
                Token.Kind = ScriptTokenKind.Integer;
            }
        }

        void ReadString(char quote)
        {
            var begin = position++;
            while (position < text.Length && text[position] != quote)
            {
                position++;
            }

            if (position >= text.Length) throw Fail(begin, "unterminated string");

            Token.Kind = ScriptTokenKind.String;
            Token.Text = text.Substring(begin + 1, position - begin - 1);
            position++;
        }
    }
}
