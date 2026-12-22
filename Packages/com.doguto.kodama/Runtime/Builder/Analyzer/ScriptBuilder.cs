using System.Collections.Generic;
using System.Globalization;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 属性に書かれたスクリプトを読み、検査する
    internal static class ScriptBuilder
    {
        // <If> / <While> / <IfElse> の属性 if
        public static ScriptExpression BuildCondition(XmlElement element)
        {
            var condition = ScriptParser.ParseCondition(GetRequiredAttribute(element, "if"), element.Location.File, element.GetValuePositions("if"));
            CheckRootKeys(condition);
            return condition;
        }

        // <Script> の属性 code
        public static List<ScriptStatement> BuildStatements(XmlElement element)
        {
            var statements = ScriptParser.ParseStatements(GetRequiredAttribute(element, "code"), element.Location.File, element.GetValuePositions("code"));
            foreach (var statement in statements)
            {
                if (KeyNotation.IsRootKey(statement.Variable)) throw new KodamaBuildException(statement.Location, RootKeyMessage);
                CheckRootKeys(statement.Value);
            }
            return statements;
        }

        // Switch の case 1 つの条件 `variable == case`
        public static ScriptExpression BuildCaseCondition(XmlElement element, string variable, string caseValue)
        {
            var left = GetOperand(element, variable);

            // BT.CPP と同じく "1" を string とも int とも比べられるよう、case のリテラルは比べる相手の型で読む
            var right = KeyNotation.IsKey(caseValue) ? GetOperand(element, caseValue) : new ScriptCaseLiteralExpression(element.Location, caseValue);
            return new ScriptBinaryExpression(element.Location, ScriptBinaryOperator.Equal, left, right);
        }

        // "{key}" なら変数、それ以外は書き方から型を決めたリテラル
        static ScriptExpression GetOperand(XmlElement element, string text)
        {
            var location = element.Location;
            if (KeyNotation.IsKey(text))
            {
                var name = KeyNotation.GetKeyName(text);
                if (KeyNotation.IsRootKey(name)) throw Error(element, RootKeyMessage);
                return new ScriptVariableExpression(location, name);
            }

            if (text == "true" || text == "false") return new ScriptBooleanLiteralExpression(location, text == "true");
            if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer)) return new ScriptIntegerLiteralExpression(location, integer);
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) return new ScriptFloatLiteralExpression(location, number);
            return new ScriptStringLiteralExpression(location, text);
        }

        // ツリーの中身では '@' を使えない
        static void CheckRootKeys(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    if (KeyNotation.IsRootKey(variable.Name)) throw new KodamaBuildException(variable.Location, RootKeyMessage);
                    break;
                case ScriptCallExpression call:
                    foreach (var argument in call.Arguments)
                    {
                        if (argument.IsKey && KeyNotation.IsRootKey(argument.Text)) throw new KodamaBuildException(argument.Location, RootKeyMessage);
                    }
                    break;
                case ScriptUnaryExpression unary:
                    CheckRootKeys(unary.Operand);
                    break;
                case ScriptBinaryExpression binary:
                    CheckRootKeys(binary.Left);
                    CheckRootKeys(binary.Right);
                    break;
                case ScriptTernaryExpression ternary:
                    CheckRootKeys(ternary.Condition);
                    CheckRootKeys(ternary.WhenTrue);
                    CheckRootKeys(ternary.WhenFalse);
                    break;
            }
        }
    }
}
