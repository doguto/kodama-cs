using System.Collections.Generic;
using System.Globalization;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 属性に書かれたスクリプトを読み、検査する
    internal static class ScriptBuilder
    {
        // <If> / <While> / <IfElse> の属性 if
        public static ScriptExpression BuildCondition(XmlElement element, AnalyzerContext context)
        {
            var condition = ScriptParser.ParseCondition(GetRequiredAttribute(element, "if"), element.Location.File, element.GetValuePositions("if"));
            CheckExpression(condition, context);
            context.Conditions.Add(condition);
            return condition;
        }

        // <Script> の属性 code
        public static List<ScriptStatement> BuildStatements(XmlElement element, AnalyzerContext context)
        {
            var statements = ScriptParser.ParseStatements(GetRequiredAttribute(element, "code"), element.Location.File, element.GetValuePositions("code"));
            foreach (var statement in statements)
            {
                if (KeyNotation.IsRootKey(statement.Variable)) throw new KodamaBuildException(statement.Location, RootKeyMessage);
                context.ScriptVariables.TryAdd(statement.Variable, statement.Location);
                context.WrittenByScripts.Add(statement.Variable);
                CheckExpression(statement.Value, context);
            }
            context.Scripts.Add(statements);
            return statements;
        }

        // Switch の case 1 つの条件 `variable == case`
        public static ScriptExpression BuildCaseCondition(XmlElement element, string variable, string caseValue, AnalyzerContext context)
        {
            var left = GetOperand(element, variable);

            // BT.CPP と同じく "1" を string とも int とも比べられるよう、case のリテラルは比べる相手の型で読む
            var right = KeyNotation.IsKey(caseValue) ? GetOperand(element, caseValue) : new ScriptCaseLiteralExpression(element.Location, caseValue);
            var condition = new ScriptBinaryExpression(element.Location, ScriptBinaryOperator.Equal, left, right);
            CheckExpression(condition, context);
            context.Conditions.Add(condition);
            return condition;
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

        // ツリーの中身では '@' を使えない. ScriptFunction の呼び出しは、引数をポートとして検査する
        static void CheckExpression(ScriptExpression expression, AnalyzerContext context)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    if (KeyNotation.IsRootKey(variable.Name)) throw new KodamaBuildException(variable.Location, RootKeyMessage);
                    context.ScriptVariables.TryAdd(variable.Name, variable.Location);
                    break;
                case ScriptCallExpression call:
                    CheckCall(call, context);
                    break;
                case ScriptUnaryExpression unary:
                    CheckExpression(unary.Operand, context);
                    break;
                case ScriptBinaryExpression binary:
                    CheckExpression(binary.Left, context);
                    CheckExpression(binary.Right, context);
                    break;
                case ScriptTernaryExpression ternary:
                    CheckExpression(ternary.Condition, context);
                    CheckExpression(ternary.WhenTrue, context);
                    CheckExpression(ternary.WhenFalse, context);
                    break;
            }
        }

        // 未登録の名前は、strict でなければ検査しない
        static void CheckCall(ScriptCallExpression call, AnalyzerContext context)
        {
            var schema = ComponentRegistry.GetSchema(call.Name);
            if (schema == null && context.Strict) throw new KodamaBuildException(call.Location, $"unknown script function '{call.Name}'");
            if (schema != null && schema.Category != ComponentCategory.ScriptFunction)
            {
                throw new KodamaBuildException(call.Location, $"'{call.Name}' is not a script function (derive it from ScriptFunction)");
            }

            var arguments = call.Arguments;
            for (var i = 0; i < arguments.Length; i++)
            {
                var argument = arguments[i];
                for (var other = 0; other < i; other++)
                {
                    if (arguments[other].Port == argument.Port) throw new KodamaBuildException(argument.Location, $"argument '{argument.Port}' is given twice");
                }
                if (argument.IsKey && KeyNotation.IsRootKey(argument.Text)) throw new KodamaBuildException(argument.Location, RootKeyMessage);
                if (schema == null)
                {
                    if (argument.IsKey) AnalyzerContext.AddKey(context.Keys, argument.Text, new IrKey(null, false, false, argument.Location));
                    continue;
                }

                var port = schema.GetPort(argument.Port);
                if (port == null) throw new KodamaBuildException(argument.Location, $"{call.Name} has no port '{argument.Port}'");
                if (argument.IsKey)
                {
                    AnalyzerContext.AddKey(context.Keys, argument.Text, new IrKey(port.Type, true, false, argument.Location));
                    continue;
                }

                CheckLiteral(argument.Location, $"port '{argument.Port}' of {call.Name}", port.Type, argument.Text);
            }
            if (schema == null) return;

            foreach (var port in schema.Ports)
            {
                if (port.HasDefault) continue;

                var given = false;
                foreach (var argument in arguments)
                {
                    given |= argument.Port == port.Name;
                }
                if (!given) throw new KodamaBuildException(call.Location, $"{call.Name} requires argument '{port.Name}'");
            }
        }
    }
}
