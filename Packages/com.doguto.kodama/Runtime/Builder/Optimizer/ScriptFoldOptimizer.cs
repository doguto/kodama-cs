namespace Kodama
{
    // 条件とスクリプトの式のうち、リテラルだけの部分を先に計算する. 式に副作用はないので、
    // 片方がリテラルの && と || も短くする（x && false は false、x && true は x）
    internal static class ScriptFoldOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            switch (node)
            {
                case IrIf ifNode: ifNode.Condition = Fold(ifNode.Condition); break;
                case IrWhile whileNode: whileNode.Condition = Fold(whileNode.Condition); break;
                case IrIfElse ifElse: ifElse.Condition = Fold(ifElse.Condition); break;
                case IrSwitch switchNode:
                    for (var i = 0; i < switchNode.Cases.Length; i++)
                    {
                        switchNode.Cases[i] = Fold(switchNode.Cases[i]);
                    }
                    break;
                case IrScript script:
                    for (var i = 0; i < script.Statements.Count; i++)
                    {
                        var statement = script.Statements[i];
                        script.Statements[i] = new ScriptStatement(statement.Location, statement.Variable, statement.Assignment, Fold(statement.Value));
                    }
                    break;
            }
            return node;
        }

        static ScriptExpression Fold(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptUnaryExpression unary:
                {
                    var operand = Fold(unary.Operand);
                    var folded = new ScriptUnaryExpression(unary.Location, unary.Operator, operand);
                    if (IsLiteral(operand)) return ScriptCompiler.EvaluateLiterals(folded);

                    // !!x は x
                    if (unary.Operator == ScriptUnaryOperator.Not && operand is ScriptUnaryExpression inner) return inner.Operand;
                    return folded;
                }
                case ScriptBinaryExpression binary:
                {
                    var left = Fold(binary.Left);
                    var right = Fold(binary.Right);
                    if (binary.Operator == ScriptBinaryOperator.And || binary.Operator == ScriptBinaryOperator.Or)
                    {
                        // && の true と || の false は結果に影響しない. 逆の値なら、それが結果になる
                        var ignored = binary.Operator == ScriptBinaryOperator.And;
                        if (left is ScriptBooleanLiteralExpression leftLiteral) return leftLiteral.Value == ignored ? right : left;
                        if (right is ScriptBooleanLiteralExpression rightLiteral) return rightLiteral.Value == ignored ? left : right;
                    }

                    var folded = new ScriptBinaryExpression(binary.Location, binary.Operator, left, right);
                    return IsLiteral(left) && IsLiteral(right) ? ScriptCompiler.EvaluateLiterals(folded) : folded;
                }
                case ScriptTernaryExpression ternary:
                {
                    var condition = Fold(ternary.Condition);
                    var whenTrue = Fold(ternary.WhenTrue);
                    var whenFalse = Fold(ternary.WhenFalse);
                    var folded = new ScriptTernaryExpression(ternary.Location, condition, whenTrue, whenFalse);

                    // 片方が int、もう片方が float なら結果は float になるので、条件だけがリテラルのときは残す
                    return IsLiteral(condition) && IsLiteral(whenTrue) && IsLiteral(whenFalse) ? ScriptCompiler.EvaluateLiterals(folded) : folded;
                }
            }
            return expression;
        }

        static bool IsLiteral(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptIntegerLiteralExpression _:
                case ScriptFloatLiteralExpression _:
                case ScriptBooleanLiteralExpression _:
                case ScriptStringLiteralExpression _:
                case ScriptCaseLiteralExpression _:
                    return true;
            }
            return false;
        }
    }
}
