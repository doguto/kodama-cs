namespace Kodama
{
    // 子の結果を付け替えるだけのデコレータ（Inverter・ForceSuccess・ForceFailure）をまとめる.
    // 子が定数なら付け替えた定数に、付け替えの入れ子なら 1 つの付け替えにする
    internal static class StatusMapOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrDecorator outer)) return node;
            if (outer.Kind == IrDecoratorKind.KeepRunningUntilFailure) return node;

            if (outer.Child is IrConstant constant)
            {
                var status = outer.Kind switch
                {
                    IrDecoratorKind.ForceSuccess => Status.Success,
                    IrDecoratorKind.ForceFailure => Status.Failure,
                    _ => constant.Status == Status.Success ? Status.Failure : Status.Success,
                };
                return new IrConstant(outer.Name, outer.Location, status);
            }

            if (!(outer.Child is IrDecorator inner)) return node;
            if (inner.Kind == IrDecoratorKind.KeepRunningUntilFailure) return node;

            // 外側が ForceSuccess・ForceFailure なら、内側の結果に関係なく決まる
            var kind = outer.Kind;
            if (outer.Kind == IrDecoratorKind.Inverter)
            {
                if (inner.Kind == IrDecoratorKind.Inverter) return inner.Child;
                kind = inner.Kind == IrDecoratorKind.ForceSuccess ? IrDecoratorKind.ForceFailure : IrDecoratorKind.ForceSuccess;
            }
            return new IrDecorator(outer.Name, outer.Location, kind, inner.Child);
        }
    }
}
