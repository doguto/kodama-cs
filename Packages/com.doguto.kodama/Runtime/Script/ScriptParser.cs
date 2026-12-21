using System.Collections.Generic;

namespace Kodama
{
    // 構文エラーは "file:line:column: ..." の KodamaBuildException を投げる.
    // positions は ScriptLexer と同じ（XML の属性値なら XmlAttribute.ValuePositions）
    internal sealed class ScriptParser
    {
        // 優先順位: || < && < == != < 比較 < + - < * / %
        static readonly (string Text, ScriptOperation Operation, int Level)[] binaryOperators =
        {
            ("||", ScriptOperation.Or, 0),
            ("&&", ScriptOperation.And, 1),
            ("==", ScriptOperation.Equal, 2),
            ("!=", ScriptOperation.NotEqual, 2),
            ("<", ScriptOperation.Less, 3),
            ("<=", ScriptOperation.LessEqual, 3),
            (">", ScriptOperation.Greater, 3),
            (">=", ScriptOperation.GreaterEqual, 3),
            ("+", ScriptOperation.Add, 4),
            ("-", ScriptOperation.Subtract, 4),
            ("*", ScriptOperation.Multiply, 5),
            ("/", ScriptOperation.Divide, 5),
            ("%", ScriptOperation.Modulo, 5),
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

            var statement = new ScriptStatement { Variable = lexer.Token.Text, Location = lexer.GetLocation(lexer.Token.At) };
            lexer.Next();

            if (lexer.Is(":=") || lexer.Is("=")) statement.Assignment = ScriptAssignment.Set;
            else if (lexer.Is("+=")) statement.Assignment = ScriptAssignment.Add;
            else if (lexer.Is("-=")) statement.Assignment = ScriptAssignment.Subtract;
            else if (lexer.Is("*=")) statement.Assignment = ScriptAssignment.Multiply;
            else if (lexer.Is("/=")) statement.Assignment = ScriptAssignment.Divide;
            else throw lexer.Fail(lexer.Token.At, "expected an assignment (:=, =, +=, -=, *=, /=)");
            lexer.Next();

            statement.Value = ReadExpression();
            return statement;
        }

        ScriptExpression CreateNode(ScriptOperation operation, int at, params ScriptExpression[] children) =>
            new ScriptExpression { Operation = operation, Location = lexer.GetLocation(at), Children = children };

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
            return CreateNode(ScriptOperation.Conditional, at, condition, whenTrue, whenFalse);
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
                left = CreateNode(binaryOperators[found].Operation, at, left, right);
            }
        }

        ScriptExpression ReadUnary()
        {
            var at = lexer.Token.At;
            if (lexer.Is("-"))
            {
                lexer.Next();
                return CreateNode(ScriptOperation.Negate, at, ReadUnary());
            }

            if (lexer.Is("!"))
            {
                lexer.Next();
                return CreateNode(ScriptOperation.Not, at, ReadUnary());
            }

            return ReadPrimary();
        }

        ScriptExpression ReadPrimary()
        {
            var token = lexer.Token;
            var expression = new ScriptExpression { Location = lexer.GetLocation(token.At) };
            switch (token.Kind)
            {
                case ScriptTokenKind.Integer:
                    expression.LiteralType = ScriptType.Integer;
                    expression.Integer = token.Integer;
                    break;

                case ScriptTokenKind.Float:
                    expression.LiteralType = ScriptType.Float;
                    expression.Number = token.Number;
                    break;

                case ScriptTokenKind.True:
                case ScriptTokenKind.False:
                    expression.LiteralType = ScriptType.Boolean;
                    expression.Boolean = token.Kind == ScriptTokenKind.True;
                    break;

                case ScriptTokenKind.String:
                    expression.LiteralType = ScriptType.String;
                    expression.Text = token.Text;
                    break;

                case ScriptTokenKind.Identifier:
                    expression.Operation = ScriptOperation.Variable;
                    expression.Text = token.Text;
                    lexer.Next();
                    if (lexer.Is("(")) ReadCall(expression);
                    return expression;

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

        // Name(port: value, ...). 値はポートの属性と同じく、キーかリテラル
        void ReadCall(ScriptExpression expression)
        {
            expression.Operation = ScriptOperation.Call;
            expression.Arguments = new List<ScriptCallArgument>();
            lexer.Next();

            while (!lexer.Is(")"))
            {
                if (expression.Arguments.Count != 0)
                {
                    if (!lexer.Is(",")) throw lexer.Fail(lexer.Token.At, "expected ',' or ')'");
                    lexer.Next();
                }

                if (lexer.Token.Kind != ScriptTokenKind.Identifier) throw lexer.Fail(lexer.Token.At, "expected an argument name (port: value)");
                var argument = new ScriptCallArgument { Port = lexer.Token.Text, Location = lexer.GetLocation(lexer.Token.At) };
                lexer.Next();

                if (!lexer.Is(":")) throw lexer.Fail(lexer.Token.At, "expected ':' after the argument name");
                lexer.Next();

                var at = lexer.Token.At;
                var negative = lexer.Is("-");
                if (negative) lexer.Next();

                switch (lexer.Token.Kind)
                {
                    case ScriptTokenKind.Identifier:
                        if (negative) throw lexer.Fail(at, "cannot negate a key");
                        argument.IsKey = true;
                        argument.Text = lexer.Token.Text;
                        break;

                    case ScriptTokenKind.Integer:
                    case ScriptTokenKind.Float:
                        argument.Text = negative ? "-" + lexer.Token.Text : lexer.Token.Text;
                        break;

                    case ScriptTokenKind.String:
                    case ScriptTokenKind.True:
                    case ScriptTokenKind.False:
                        if (negative) throw lexer.Fail(at, "cannot negate '" + lexer.Token.Text + "'");
                        argument.Text = lexer.Token.Text;
                        break;

                    default:
                        throw lexer.Fail(lexer.Token.At, "an argument must be a key or a literal");
                }

                lexer.Next();
                expression.Arguments.Add(argument);
            }

            lexer.Next();
        }
    }
}
