using System.Collections.Generic;

namespace Kodama
{
    // Sequence・SequenceWithMemory・Fallback の定数の子を外す.
    // 次の子へ進むだけの定数は消し、そこで終わる定数なら、届かない後ろの子を消す
    internal static class ConstantChildOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrControl control)) return node;

            // 次の子へ進む結果. 全部の子で進んだら、これがそのまま結果になる
            var next = control.Kind == IrControlKind.Fallback ? Status.Failure : Status.Success;
            var children = new List<IrNode>();
            foreach (var child in control.Children)
            {
                var constant = child as IrConstant;
                if (constant != null && constant.Status == next) continue;
                children.Add(child);
                if (constant != null) break;
            }

            if (children.Count == 0) return new IrConstant(control.Name, control.Location, next);
            return new IrControl(control.Name, control.Location, control.Kind, children.ToArray());
        }
    }
}
