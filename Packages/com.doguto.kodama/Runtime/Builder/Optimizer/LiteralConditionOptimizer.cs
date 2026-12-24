namespace Kodama
{
    // 条件が true か false と書かれた If・While・IfElse を外す. SubTree の引数にリテラルを渡したときも、条件がリテラルになる
    internal static class LiteralConditionOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            switch (node)
            {
                case IrIf ifNode when ifNode.Condition is ScriptBooleanLiteralExpression literal:
                    if (literal.Value) return ifNode.Child;
                    return new IrConstant(ifNode.Name, ifNode.Location, ifNode.Otherwise);

                // 条件がずっと真なら、子が Success の間入り直すだけなので Repeat と同じ
                case IrWhile whileNode when whileNode.Condition is ScriptBooleanLiteralExpression literal:
                    if (literal.Value) return new IrRepeat(whileNode.Name, whileNode.Location, whileNode.LoopCount, whileNode.Child);
                    return new IrConstant(whileNode.Name, whileNode.Location, whileNode.Otherwise);

                case IrIfElse ifElse when ifElse.Condition is ScriptBooleanLiteralExpression literal:
                    return literal.Value ? ifElse.WhenTrue : ifElse.WhenFalse;
            }
            return node;
        }
    }
}
