using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class ScriptParserTests
    {
        static readonly Dictionary<ScriptBinaryOperator, string> binarySymbols = new Dictionary<ScriptBinaryOperator, string>
        {
            { ScriptBinaryOperator.Multiply, "*" }, { ScriptBinaryOperator.Divide, "/" }, { ScriptBinaryOperator.Modulo, "%" },
            { ScriptBinaryOperator.Add, "+" }, { ScriptBinaryOperator.Subtract, "-" },
            { ScriptBinaryOperator.Less, "<" }, { ScriptBinaryOperator.LessEqual, "<=" },
            { ScriptBinaryOperator.Greater, ">" }, { ScriptBinaryOperator.GreaterEqual, ">=" },
            { ScriptBinaryOperator.Equal, "==" }, { ScriptBinaryOperator.NotEqual, "!=" },
            { ScriptBinaryOperator.And, "&&" }, { ScriptBinaryOperator.Or, "||" },
        };

        // 木を S 式で書く. リテラルは int:1 のように型を付ける
        internal static string Dump(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptIntegerLiteralExpression literal: return "int:" + literal.Value;
                case ScriptFloatLiteralExpression literal: return "float:" + literal.Value.ToString("R", CultureInfo.InvariantCulture);
                case ScriptBooleanLiteralExpression literal: return literal.Value ? "true" : "false";
                case ScriptStringLiteralExpression literal: return "'" + literal.Value + "'";
                case ScriptCaseLiteralExpression literal: return "case:'" + literal.Text + "'";
                case ScriptVariableExpression variable: return variable.Name;
                case ScriptCallExpression call:
                    return call.Name + "(" + string.Join(", ", call.Arguments.Select(argument => argument.Port + ": " + (argument.IsKey ? argument.Text : "'" + argument.Text + "'"))) + ")";
                case ScriptUnaryExpression unary: return "(" + (unary.Operator == ScriptUnaryOperator.Negate ? "neg" : "!") + " " + Dump(unary.Operand) + ")";
                case ScriptBinaryExpression binary: return "(" + binarySymbols[binary.Operator] + " " + Dump(binary.Left) + " " + Dump(binary.Right) + ")";
                case ScriptTernaryExpression ternary: return "(? " + Dump(ternary.Condition) + " " + Dump(ternary.WhenTrue) + " " + Dump(ternary.WhenFalse) + ")";
                default: throw new System.ArgumentException(expression.GetType().Name);
            }
        }

        static string ParseCondition(string text) => Dump(ScriptParser.ParseCondition(text, "t.xml", null));

        static string ErrorOf(string text) => Assert.Throws<KodamaBuildException>(() => ScriptParser.ParseCondition(text, "t.xml", null)).Message;

        static string StatementErrorOf(string text) => Assert.Throws<KodamaBuildException>(() => ScriptParser.ParseStatements(text, "t.xml", null)).Message;

        [TestCase("a + b * c", "(+ a (* b c))")]
        [TestCase("(a + b) * c", "(* (+ a b) c)")]
        [TestCase("a - b - c", "(- (- a b) c)")]
        [TestCase("a / b % c", "(% (/ a b) c)")]
        [TestCase("a || b && c == d < e + f * g", "(|| a (&& b (== c (< d (+ e (* f g))))))")]
        [TestCase("a < b == c >= d", "(== (< a b) (>= c d))")]
        [TestCase("a != b <= c > d", "(!= a (> (<= b c) d))")]
        [TestCase("- - a", "(neg (neg a))")]
        [TestCase("!a && b", "(&& (! a) b)")]
        [TestCase("-a * b", "(* (neg a) b)")]
        [TestCase("a ? b : c ? d : e", "(? a b (? c d e))")]
        [TestCase("a || b ? c + 1 : d", "(? (|| a b) (+ c int:1) d)")]
        [TestCase("a ? b ? c : d : e", "(? a (? b c d) e)")]
        public void FollowsPrecedenceAndAssociativity(string text, string expected)
        {
            Assert.That(ParseCondition(text), Is.EqualTo(expected));
        }

        [TestCase("42", "int:42")]
        [TestCase("9223372036854775807", "int:9223372036854775807")]
        [TestCase("1.5", "float:1.5")]
        [TestCase(".5", "float:0.5")]
        [TestCase("2.", "float:2")]
        [TestCase("1e3", "float:1000")]
        [TestCase("2.5E-2", "float:0.025")]
        [TestCase("1e+2", "float:100")]
        [TestCase("true", "true")]
        [TestCase("false", "false")]
        [TestCase("'it'", "'it'")]
        [TestCase("\"say 'hi'\"", "'say 'hi''")]
        [TestCase("''", "''")]
        public void ReadsLiterals(string text, string expected)
        {
            Assert.That(ParseCondition(text), Is.EqualTo(expected));
        }

        // '@' は直後に識別子が続くときだけ名前の先頭になる
        [TestCase("speed_2", "speed_2")]
        [TestCase("_x", "_x")]
        [TestCase("@self", "@self")]
        [TestCase("trueish", "trueish")]
        public void ReadsVariables(string text, string expected)
        {
            Assert.That(ParseCondition(text), Is.EqualTo(expected));
        }

        // 引数はキー（波括弧なし）かリテラル. 数値には '-' を付けられる
        [Test]
        public void ReadsCalls()
        {
            Assert.That(ParseCondition("CanSee(target: player, range: -1.5, tag: 'enemy', loud: true, count: 3)"),
                Is.EqualTo("CanSee(target: player, range: '-1.5', tag: 'enemy', loud: 'true', count: '3')"));
            Assert.That(ParseCondition("Ready()"), Is.EqualTo("Ready()"));
            Assert.That(ParseCondition("!Ready() && IsPositive(x: n)"), Is.EqualTo("(&& (! Ready()) IsPositive(x: n))"));
        }

        [Test]
        public void ReadsStatements()
        {
            var statements = ScriptParser.ParseStatements(";a := 1; b = c + 1;; c += 2; d -= 3; e *= 4; f /= 5;", "t.xml", null);

            Assert.That(statements.Select(statement => statement.Variable), Is.EqualTo(new[] { "a", "b", "c", "d", "e", "f" }));
            Assert.That(statements.Select(statement => statement.Assignment), Is.EqualTo(new[]
            {
                ScriptAssignment.Set, ScriptAssignment.Set, ScriptAssignment.Add, ScriptAssignment.Subtract, ScriptAssignment.Multiply, ScriptAssignment.Divide,
            }));
            Assert.That(Dump(statements[1].Value), Is.EqualTo("(+ c int:1)"));
        }

        // 二項演算子は演算子の位置、三項演算子は条件の先頭の位置
        [Test]
        public void ExpressionLocationsPointAtTheSource()
        {
            var ternary = (ScriptTernaryExpression)ScriptParser.ParseCondition("a ? b + 1 : c", "t.xml", null);
            var add = (ScriptBinaryExpression)ternary.WhenTrue;

            Assert.That(ternary.Location.ToString(), Is.EqualTo("t.xml:1:1"));
            Assert.That(add.Location.ToString(), Is.EqualTo("t.xml:1:7"));
            Assert.That(add.Right.Location.ToString(), Is.EqualTo("t.xml:1:9"));

            var call = (ScriptCallExpression)ScriptParser.ParseCondition("F(x: 1,  y: k)", "t.xml", null);
            Assert.That(call.Arguments[1].Location.ToString(), Is.EqualTo("t.xml:1:10"));

            var statement = ScriptParser.ParseStatements("x := 1;\n  y := 2", "t.xml", null)[1];
            Assert.That(statement.Location.ToString(), Is.EqualTo("t.xml:1:11"));
        }

        // XML の属性から読むと、実体参照や改行をまたいでも元ファイルの位置を指す
        [Test]
        public void ErrorsInAnAttributePointAtTheXmlSource()
        {
            var element = XmlParser.Parse("<Kodama>\n  <If if='a &amp;&amp;\n    @'/>\n</Kodama>", "t.xml").Children[0];

            var message = Assert.Throws<KodamaBuildException>(() => ScriptParser.ParseCondition(element.GetAttributeValue("if"), "t.xml", element.GetValuePositions("if"))).Message;
            Assert.That(message, Is.EqualTo("t.xml:3:5: unexpected character '@'"));

            // 末尾より後ろは、最後の文字（2つ目の &amp; の '&'）の次の列
            var end = XmlParser.Parse("<If if='a &amp;&amp;'/>", "t.xml");
            message = Assert.Throws<KodamaBuildException>(() => ScriptParser.ParseCondition(end.GetAttributeValue("if"), "t.xml", end.GetValuePositions("if"))).Message;
            Assert.That(message, Is.EqualTo("t.xml:1:17: unexpected end of expression"));
        }

        [TestCase("a == ", "t.xml:1:6: unexpected end of expression")]
        [TestCase("", "t.xml:1:1: unexpected end of expression")]
        [TestCase("a && @", "t.xml:1:6: unexpected character '@'")]
        [TestCase("a # b", "t.xml:1:3: unexpected character '#'")]
        [TestCase("a b", "t.xml:1:3: unexpected 'b'")]
        [TestCase("a)", "t.xml:1:2: unexpected ')'")]
        [TestCase("* a", "t.xml:1:1: unexpected '*'")]
        [TestCase("(a + b", "t.xml:1:7: expected ')'")]
        [TestCase("a ? b", "t.xml:1:6: expected ':'")]
        [TestCase("1e", "t.xml:1:1: bad number")]
        [TestCase("12abc", "t.xml:1:1: bad number")]
        [TestCase("1.5.2", "t.xml:1:4: unexpected '.2'")]
        [TestCase("9223372036854775808", "t.xml:1:1: integer out of range")]
        [TestCase("1e999", "t.xml:1:1: float out of range")]
        [TestCase("a == 'open", "t.xml:1:6: unterminated string")]
        [TestCase("IsPositive(x 1)", "t.xml:1:14: expected ':' after the argument name")]
        [TestCase("IsPositive(x: 1 y: 2)", "t.xml:1:17: expected ',' or ')'")]
        [TestCase("IsPositive(x: n + 1)", "t.xml:1:17: expected ',' or ')'")]
        [TestCase("IsPositive(x: 1", "t.xml:1:16: expected ',' or ')'")]
        [TestCase("IsPositive(1)", "t.xml:1:12: expected an argument name (port: value)")]
        [TestCase("IsPositive(x: -n)", "t.xml:1:15: cannot negate a key")]
        [TestCase("IsPositive(x: -true)", "t.xml:1:15: cannot negate 'true'")]
        [TestCase("IsPositive(x: -'s')", "t.xml:1:15: cannot negate 's'")]
        [TestCase("IsPositive(x: (1))", "t.xml:1:15: an argument must be a key or a literal")]
        [TestCase("IsPositive(x: F())", "t.xml:1:16: expected ',' or ')'")]
        public void ReportsConditionErrors(string text, string expected)
        {
            Assert.That(ErrorOf(text), Is.EqualTo(expected));
        }

        [TestCase("x := 1 y := 2", "t.xml:1:8: expected ';'")]
        [TestCase("1 := x", "t.xml:1:1: expected a variable to assign")]
        [TestCase("x == 1", "t.xml:1:3: expected an assignment (:=, =, +=, -=, *=, /=)")]
        [TestCase("x %= 1", "t.xml:1:3: expected an assignment (:=, =, +=, -=, *=, /=)")]
        [TestCase("x :=", "t.xml:1:5: unexpected end of expression")]
        [TestCase("", "t.xml:1:1: empty script")]
        [TestCase(" ; ;", "t.xml:1:1: empty script")]
        public void ReportsStatementErrors(string text, string expected)
        {
            Assert.That(StatementErrorOf(text), Is.EqualTo(expected));
        }
    }
}
