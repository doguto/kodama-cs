using System.Collections.Generic;
using System.Globalization;

namespace Kodama
{
    internal sealed class ScriptTypeChecker
    {
        readonly Dictionary<string, ScriptVariableType> variableTypes;

        // 型の誤りで例外を投げる
        readonly bool strict;

        // 型の決まらない変数で例外を投げる
        readonly bool final;

        ScriptTypeChecker(Dictionary<string, ScriptVariableType> variableTypes, bool strict, bool final)
        {
            this.variableTypes = variableTypes;
            this.strict = strict;
            this.final = final;
        }

        // 代入から変数の型を不動点まで推論し、すべての式と代入を型検査する.
        //   final = false: 型の決まらない変数は、登録内容を知らない検査ツールでは未登録の葉のポート由来かもしれないので保留
        //   final = true: 型の決まらない変数はエラー
        // 推論では int の変数に float を代入すると float に広げる. それ以外の食い違いはエラー
        public static void Infer(List<ScriptExpression> conditions, List<List<ScriptStatement>> scripts, Dictionary<string, ScriptVariableType> variableTypes, bool final)
        {
            var inference = new ScriptTypeChecker(variableTypes, false, false);
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var statements in scripts)
                {
                    foreach (var statement in statements)
                    {
                        var valueType = inference.GetExpressionType(statement.Value);
                        if (valueType == ScriptType.Unknown) continue;

                        variableTypes.TryGetValue(statement.Variable, out var variable);
                        if (variable.Fixed) continue;

                        // x += 0.5 も int の x を float に広げる. 型の決まらない変数は += では決めない
                        var widens = variable.Type == ScriptType.Integer && valueType == ScriptType.Float;
                        if (statement.Assignment == ScriptAssignment.Set ? variable.Type == ScriptType.Unknown || widens : widens)
                        {
                            variableTypes[statement.Variable] = new ScriptVariableType(valueType, false);
                            changed = true;
                        }
                    }
                }
            }

            var checker = new ScriptTypeChecker(variableTypes, true, final);
            foreach (var condition in conditions)
            {
                var type = checker.GetExpressionType(condition);
                if (type != ScriptType.Unknown && type != ScriptType.Boolean) throw new KodamaBuildException(condition.Location, "condition must be bool, got " + GetName(type));
            }
            foreach (var statements in scripts)
            {
                foreach (var statement in statements)
                {
                    checker.Check(statement);
                }
            }
        }

        // Infer で検査済みであること
        public static ScriptType GetExpressionType(ScriptExpression expression, Dictionary<string, ScriptVariableType> variableTypes) =>
            new ScriptTypeChecker(variableTypes, false, false).GetExpressionType(expression);

        internal static string GetName(ScriptType type)
        {
            switch (type)
            {
                case ScriptType.Integer: return "int";
                case ScriptType.Float: return "float";
                case ScriptType.Boolean: return "bool";
                case ScriptType.String: return "string";
                default: return "unknown";
            }
        }

        static bool IsNumeric(ScriptType type) => type == ScriptType.Integer || type == ScriptType.Float;

        ScriptType Fail(Location location, string message)
        {
            if (strict) throw new KodamaBuildException(location, message);
            return ScriptType.Unknown;
        }

        ScriptType GetVariableType(string name, Location location)
        {
            if (variableTypes.TryGetValue(name, out var variable) && variable.Type != ScriptType.Unknown) return variable.Type;
            if (final) throw new KodamaBuildException(location, $"nothing defines '{name}' (declare it with <Variable> if it is set from outside the tree)");
            return ScriptType.Unknown;
        }

        ScriptType GetExpressionType(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptIntegerLiteralExpression _: return ScriptType.Integer;
                case ScriptFloatLiteralExpression _: return ScriptType.Float;
                case ScriptBooleanLiteralExpression _: return ScriptType.Boolean;
                case ScriptStringLiteralExpression _: return ScriptType.String;
                case ScriptVariableExpression variable: return GetVariableType(variable.Name, variable.Location);

                // 引数はポートなので、型は Analyzer がポートの型で検査する
                case ScriptCallExpression _: return ScriptType.Boolean;

                case ScriptUnaryExpression unary:
                {
                    var type = GetExpressionType(unary.Operand);
                    if (unary.Operator == ScriptUnaryOperator.Negate)
                    {
                        if (type == ScriptType.Unknown || IsNumeric(type)) return type;
                        return Fail(unary.Location, "cannot negate " + GetName(type));
                    }
                    if (type != ScriptType.Unknown && type != ScriptType.Boolean) return Fail(unary.Location, "'!' needs bool, got " + GetName(type));
                    return ScriptType.Boolean;
                }

                case ScriptBinaryExpression binary: return GetBinaryType(binary);

                case ScriptTernaryExpression ternary:
                {
                    var condition = GetExpressionType(ternary.Condition);
                    var whenTrue = GetExpressionType(ternary.WhenTrue);
                    var whenFalse = GetExpressionType(ternary.WhenFalse);
                    if (condition != ScriptType.Unknown && condition != ScriptType.Boolean) Fail(ternary.Condition.Location, "condition must be bool, got " + GetName(condition));

                    if (whenTrue == ScriptType.Unknown || whenFalse == ScriptType.Unknown) return ScriptType.Unknown;
                    if (whenTrue == whenFalse) return whenTrue;
                    if (IsNumeric(whenTrue) && IsNumeric(whenFalse)) return ScriptType.Float;
                    return Fail(ternary.Location, $"branches have different types: {GetName(whenTrue)} and {GetName(whenFalse)}");
                }
            }
            return ScriptType.Unknown;
        }

        ScriptType GetBinaryType(ScriptBinaryExpression binary)
        {
            var left = GetExpressionType(binary.Left);
            var right = GetExpressionType(binary.Right);
            var numeric = (left == ScriptType.Unknown || IsNumeric(left)) && (right == ScriptType.Unknown || IsNumeric(right));

            switch (binary.Operator)
            {
                case ScriptBinaryOperator.Add:
                case ScriptBinaryOperator.Subtract:
                case ScriptBinaryOperator.Multiply:
                case ScriptBinaryOperator.Divide:
                case ScriptBinaryOperator.Modulo:
                    if (!numeric) return Fail(binary.Location, $"arithmetic on {GetName(left)} and {GetName(right)}");
                    if (binary.Operator == ScriptBinaryOperator.Modulo && (left == ScriptType.Float || right == ScriptType.Float)) return Fail(binary.Location, "'%' needs int operands");
                    if (left == ScriptType.Unknown || right == ScriptType.Unknown) return ScriptType.Unknown;
                    return left == ScriptType.Float || right == ScriptType.Float ? ScriptType.Float : ScriptType.Integer;

                case ScriptBinaryOperator.Less:
                case ScriptBinaryOperator.LessEqual:
                case ScriptBinaryOperator.Greater:
                case ScriptBinaryOperator.GreaterEqual:
                    if (!numeric) Fail(binary.Location, $"cannot order {GetName(left)} and {GetName(right)}");
                    return ScriptType.Boolean;

                case ScriptBinaryOperator.Equal:
                case ScriptBinaryOperator.NotEqual:
                    if (binary.Right is ScriptCaseLiteralExpression caseValue)
                    {
                        var readable = left switch
                        {
                            ScriptType.Integer => long.TryParse(caseValue.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
                            ScriptType.Float => double.TryParse(caseValue.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
                            ScriptType.Boolean => caseValue.Text == "true" || caseValue.Text == "false",
                            _ => true,
                        };
                        if (!readable) Fail(caseValue.Location, $"cannot read case '{caseValue.Text}' as {GetName(left)}");
                        return ScriptType.Boolean;
                    }
                    var comparable = left == right || (IsNumeric(left) && IsNumeric(right));
                    if (left != ScriptType.Unknown && right != ScriptType.Unknown && !comparable) Fail(binary.Location, $"cannot compare {GetName(left)} with {GetName(right)}");
                    return ScriptType.Boolean;

                default:
                    var symbol = binary.Operator == ScriptBinaryOperator.And ? "'&&'" : "'||'";
                    if (left != ScriptType.Unknown && left != ScriptType.Boolean) Fail(binary.Left.Location, $"{symbol} needs bool, got {GetName(left)}");
                    if (right != ScriptType.Unknown && right != ScriptType.Boolean) Fail(binary.Right.Location, $"{symbol} needs bool, got {GetName(right)}");
                    return ScriptType.Boolean;
            }
        }

        void Check(ScriptStatement statement)
        {
            var valueType = GetExpressionType(statement.Value);
            variableTypes.TryGetValue(statement.Variable, out var variable);
            var variableType = variable.Type;

            if (variableType == ScriptType.Unknown)
            {
                GetVariableType(statement.Variable, statement.Location);
                return;
            }

            if (statement.Assignment == ScriptAssignment.Set)
            {
                var widens = variableType == ScriptType.Float && valueType == ScriptType.Integer;
                if (valueType == ScriptType.Unknown || valueType == variableType || widens) return;
                Fail(statement.Value.Location, $"cannot assign {GetName(valueType)} to '{statement.Variable}' ({GetName(variableType)})");
                return;
            }

            if (!IsNumeric(variableType))
            {
                Fail(statement.Location, $"'{statement.Variable}' is {GetName(variableType)}, not a number");
                return;
            }
            if (valueType == ScriptType.Unknown) return;
            if (!IsNumeric(valueType) || (variableType == ScriptType.Integer && valueType == ScriptType.Float))
            {
                Fail(statement.Value.Location, $"cannot apply {GetName(valueType)} to '{statement.Variable}' ({GetName(variableType)})");
            }
        }
    }
}
