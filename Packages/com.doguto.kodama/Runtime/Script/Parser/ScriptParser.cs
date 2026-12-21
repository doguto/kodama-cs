using System.Collections.Generic;

namespace Kodama
{
    // 構文エラーは "file:line:column: ..." の KodamaBuildException を投げる.
    // positions は ScriptLexer と同じ（XML の属性値なら XmlAttribute.ValuePositions）
    internal sealed class ScriptParser
    {
        // 優先順位: || < && < == != < 比較 < + - < * / %
        static readonly (string Text, ScriptBinaryOperator Operator, int Level)[] binaryOperators =
        {
            ("||", ScriptBinaryOperator.Or, 0),
            ("&&", ScriptBinaryOperator.And, 1),
            ("==", ScriptBinaryOperator.Equal, 2),
            ("!=", ScriptBinaryOperator.NotEqual, 2),
            ("<", ScriptBinaryOperator.Less, 3),
            ("<=", ScriptBinaryOperator.LessEqual, 3),
            (">", ScriptBinaryOperator.Greater, 3),
            (">=", ScriptBinaryOperator.GreaterEqual, 3),
            ("+", ScriptBinaryOperator.Add, 4),
            ("-", ScriptBinaryOperator.Subtract, 4),
            ("*", ScriptBinaryOperator.Multiply, 5),
            ("/", ScriptBinaryOperator.Divide, 5),
            ("%", ScriptBinaryOperator.Modulo, 5),
        };

        readonly ScriptLexer lexer;

        ScriptParser(string text, string file, Location[] positions)
        {
            lexer = new ScriptLexer(text, file, positions);
        }

        // If・While などの if 属性
        public static ScriptExpression ParseCondition(string text, string file, Location[] positions)
        {
            var parser = new ScriptParser(text, file, positions);
            var lexer = parser.lexer;
            var expression = parser.ReadExpression();
            if (lexer.Token.Kind != ScriptTokenKind.End) throw lexer.Fail(lexer.Token.At, "unexpected '" + lexer.Token.Text + "'");
            return expression;
        }

        // Script の code 属性. ';' で区切る
        public static List<ScriptStatement> ParseStatements(string text, string file, Location[] positions)
        {
            var parser = new ScriptParser(text, file, positions);
            var lexer = parser.lexer;
            var statements = new List<ScriptStatement>();
            while (lexer.Token.Kind != ScriptTokenKind.End)
            {
                if (lexer.Is(";"))
                {
                    lexer.Next();
                    continue;
                }

                statements.Add(parser.ReadStatement());
                if (lexer.Token.Kind != ScriptTokenKind.End && !lexer.Is(";")) throw lexer.Fail(lexer.Token.At, "expected ';'");
            }

            if (statements.Count == 0) throw lexer.Fail(0, "empty script");
            return statements;
        }

        ScriptStatement ReadStatement()
        {
            if (lexer.Token.Kind != ScriptTokenKind.Identifier) throw lexer.Fail(lexer.Token.At, "expected a variable to assign");

            var location = lexer.GetLocation(lexer.Token.At);
            var variable = lexer.Token.Text;
            lexer.Next();

            ScriptAssignment assignment;
            if (lexer.Is(":=") || lexer.Is("=")) assignment = ScriptAssignment.Set;
            else if (lexer.Is("+=")) assignment = ScriptAssignment.Add;
            else if (lexer.Is("-=")) assignment = ScriptAssignment.Subtract;
            else if (lexer.Is("*=")) assignment = ScriptAssignment.Multiply;
            else if (lexer.Is("/=")) assignment = ScriptAssignment.Divide;
            else throw lexer.Fail(lexer.Token.At, "expected an assignment (:=, =, +=, -=, *=, /=)");
            lexer.Next();

            return new ScriptStatement(location, variable, assignment, ReadExpression());
        }

        // 三項演算子は右結合で、優先順位がいちばん低い
        ScriptExpression ReadExpression()
        {
            var at = lexer.Token.At;
            var condition = ReadBinary(0);
            if (!lexer.Is("?")) return condition;
            lexer.Next();

            var whenTrue = ReadExpression();
            if (!lexer.Is(":")) throw lexer.Fail(lexer.Token.At, "expected ':'");
            lexer.Next();

            var whenFalse = ReadExpression();
            return new ScriptTernaryExpression(lexer.GetLocation(at), condition, whenTrue, whenFalse);
        }

        // 二項演算子は左結合
        ScriptExpression ReadBinary(int minimumLevel)
        {
            var left = ReadUnary();
            while (true)
            {
                if (lexer.Token.Kind != ScriptTokenKind.Punctuation) return left;

                var found = -1;
                for (var index = 0; index < binaryOperators.Length; index++)
                {
                    if (binaryOperators[index].Text != lexer.Token.Text) continue;
                    found = index;
                    break;
                }

                if (found < 0 || binaryOperators[found].Level < minimumLevel) return left;

                var at = lexer.Token.At;
                lexer.Next();
                var right = ReadBinary(binaryOperators[found].Level + 1);
                left = new ScriptBinaryExpression(lexer.GetLocation(at), binaryOperators[found].Operator, left, right);
            }
        }

        ScriptExpression ReadUnary()
        {
            var at = lexer.Token.At;
            if (lexer.Is("-"))
            {
                lexer.Next();
                return new ScriptUnaryExpression(lexer.GetLocation(at), ScriptUnaryOperator.Negate, ReadUnary());
            }

            if (lexer.Is("!"))
            {
                lexer.Next();
                return new ScriptUnaryExpression(lexer.GetLocation(at), ScriptUnaryOperator.Not, ReadUnary());
            }

            return ReadPrimary();
        }

        ScriptExpression ReadPrimary()
        {
            var token = lexer.Token;
            var location = lexer.GetLocation(token.At);
            ScriptExpression expression;
            switch (token.Kind)
            {
                case ScriptTokenKind.Integer:
                    expression = new ScriptIntegerLiteralExpression(location, token.Integer);
                    break;

                case ScriptTokenKind.Float:
                    expression = new ScriptFloatLiteralExpression(location, token.Number);
                    break;

                case ScriptTokenKind.True:
                case ScriptTokenKind.False:
                    expression = new ScriptBooleanLiteralExpression(location, token.Kind == ScriptTokenKind.True);
                    break;

                case ScriptTokenKind.String:
                    expression = new ScriptStringLiteralExpression(location, token.Text);
                    break;

                case ScriptTokenKind.Identifier:
                    lexer.Next();
                    return lexer.Is("(") ? new ScriptCallExpression(location, token.Text, ReadArguments()) : new ScriptVariableExpression(location, token.Text);

                case ScriptTokenKind.Punctuation:
                    if (!lexer.Is("(")) throw lexer.Fail(token.At, "unexpected '" + token.Text + "'");
                    lexer.Next();
                    var inner = ReadExpression();
                    if (!lexer.Is(")")) throw lexer.Fail(lexer.Token.At, "expected ')'");
                    lexer.Next();
                    return inner;

                default:
                    throw lexer.Fail(token.At, "unexpected end of expression");
            }

            lexer.Next();
            return expression;
        }

        // (port: value, ...). 値はポートの属性と同じく、キーかリテラル
        ScriptCallArgument[] ReadArguments()
        {
            var arguments = new List<ScriptCallArgument>();
            lexer.Next();

            while (!lexer.Is(")"))
            {
                if (arguments.Count != 0)
                {
                    if (!lexer.Is(",")) throw lexer.Fail(lexer.Token.At, "expected ',' or ')'");
                    lexer.Next();
                }

                if (lexer.Token.Kind != ScriptTokenKind.Identifier) throw lexer.Fail(lexer.Token.At, "expected an argument name (port: value)");
                var location = lexer.GetLocation(lexer.Token.At);
                var port = lexer.Token.Text;
                lexer.Next();

                if (!lexer.Is(":")) throw lexer.Fail(lexer.Token.At, "expected ':' after the argument name");
                lexer.Next();

                var at = lexer.Token.At;
                var negative = lexer.Is("-");
                if (negative) lexer.Next();

                var isKey = false;
                string text;
                switch (lexer.Token.Kind)
                {
                    case ScriptTokenKind.Identifier:
                        if (negative) throw lexer.Fail(at, "cannot negate a key");
                        isKey = true;
                        text = lexer.Token.Text;
                        break;

                    case ScriptTokenKind.Integer:
                    case ScriptTokenKind.Float:
                        text = negative ? "-" + lexer.Token.Text : lexer.Token.Text;
                        break;

                    case ScriptTokenKind.String:
                    case ScriptTokenKind.True:
                    case ScriptTokenKind.False:
                        if (negative) throw lexer.Fail(at, "cannot negate '" + lexer.Token.Text + "'");
                        text = lexer.Token.Text;
                        break;

                    default:
                        throw lexer.Fail(lexer.Token.At, "an argument must be a key or a literal");
                }

                lexer.Next();
                arguments.Add(new ScriptCallArgument(location, port, isKey, text));
            }

            lexer.Next();
            return arguments.ToArray();
        }
    }
}
