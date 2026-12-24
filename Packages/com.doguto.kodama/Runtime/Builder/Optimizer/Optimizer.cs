using System;

namespace Kodama
{
    // Analyzer が作ったツリーを、動作を変えずに速く動く形へ書き換える. 誤りは報告しない.
    // 最適化は種類ごとのクラスに分け、ここでは子から親へ順に当てる
    internal static class Optimizer
    {
        public static void Optimize(IrTree tree)
        {
            tree.Root = Rewrite(tree.Root, node =>
            {
                node = ConstantLeafOptimizer.Optimize(node);
                node = ScriptFoldOptimizer.Optimize(node);
                node = LiteralConditionOptimizer.Optimize(node);
                node = LiteralCaseOptimizer.Optimize(node);
                node = TransparentDecoratorOptimizer.Optimize(node);
                node = ExpiredTimeoutOptimizer.Optimize(node);
                node = StatusMapOptimizer.Optimize(node);
                node = FlattenOptimizer.Optimize(node);
                node = ConstantChildOptimizer.Optimize(node);
                node = ScriptMergeOptimizer.Optimize(node);
                node = SingleChildOptimizer.Optimize(node);
                return node;
            });

            // まとめると Sequence・Fallback ではなくなり、ほかの最適化が効かなくなるので、最後に別に行う
            tree.Root = Rewrite(tree.Root, SyncGroupOptimizer.Optimize);
        }

        // node の子孫と node に、子から親の順に optimize を当てる
        static IrNode Rewrite(IrNode node, Func<IrNode, IrNode> optimize)
        {
            switch (node)
            {
                case IrDecorator decorator: decorator.Child = Rewrite(decorator.Child, optimize); break;
                case IrRepeat repeat: repeat.Child = Rewrite(repeat.Child, optimize); break;
                case IrRetry retry: retry.Child = Rewrite(retry.Child, optimize); break;
                case IrTimeout timeout: timeout.Child = Rewrite(timeout.Child, optimize); break;
                case IrDelay delay: delay.Child = Rewrite(delay.Child, optimize); break;
                case IrIf @if: @if.Child = Rewrite(@if.Child, optimize); break;
                case IrWhile @while: @while.Child = Rewrite(@while.Child, optimize); break;
                case IrCustomDecorator decorator: decorator.Child = Rewrite(decorator.Child, optimize); break;
                case IrControl control: RewriteChildren(control.Children, optimize); break;
                case IrParallel parallel: RewriteChildren(parallel.Children, optimize); break;
                case IrParallelAll parallel: RewriteChildren(parallel.Children, optimize); break;
                case IrSwitch @switch: RewriteChildren(@switch.Children, optimize); break;
                case IrCustomControl control: RewriteChildren(control.Children, optimize); break;
                case IrIfElse ifElse:
                    ifElse.WhenTrue = Rewrite(ifElse.WhenTrue, optimize);
                    ifElse.WhenFalse = Rewrite(ifElse.WhenFalse, optimize);
                    break;
            }
            return optimize(node);
        }

        static void RewriteChildren(IrNode[] children, Func<IrNode, IrNode> optimize)
        {
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = Rewrite(children[i], optimize);
            }
        }
    }
}
