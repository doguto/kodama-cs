namespace Kodama
{
    // Analyzer が作ったツリーを、動作を変えずに速く動く形へ書き換える. 誤りは報告しない.
    // 最適化は種類ごとのクラスに分け、ここでは子から親へ順に当てる
    internal static class Optimizer
    {
        public static void Optimize(IrTree tree) => tree.Root = Optimize(tree.Root);

        static IrNode Optimize(IrNode node)
        {
            switch (node)
            {
                case IrDecorator decorator: decorator.Child = Optimize(decorator.Child); break;
                case IrRepeat repeat: repeat.Child = Optimize(repeat.Child); break;
                case IrRetry retry: retry.Child = Optimize(retry.Child); break;
                case IrTimeout timeout: timeout.Child = Optimize(timeout.Child); break;
                case IrDelay delay: delay.Child = Optimize(delay.Child); break;
                case IrIf @if: @if.Child = Optimize(@if.Child); break;
                case IrWhile @while: @while.Child = Optimize(@while.Child); break;
                case IrCustomDecorator decorator: decorator.Child = Optimize(decorator.Child); break;
                case IrControl control: OptimizeChildren(control.Children); break;
                case IrParallel parallel: OptimizeChildren(parallel.Children); break;
                case IrParallelAll parallel: OptimizeChildren(parallel.Children); break;
                case IrSwitch @switch: OptimizeChildren(@switch.Children); break;
                case IrCustomControl control: OptimizeChildren(control.Children); break;
                case IrIfElse ifElse:
                    ifElse.WhenTrue = Optimize(ifElse.WhenTrue);
                    ifElse.WhenFalse = Optimize(ifElse.WhenFalse);
                    break;
            }

            node = TransparentDecoratorOptimizer.Optimize(node);
            node = FlattenOptimizer.Optimize(node);
            node = SingleChildOptimizer.Optimize(node);
            return node;
        }

        static void OptimizeChildren(IrNode[] children)
        {
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = Optimize(children[i]);
            }
        }
    }
}
