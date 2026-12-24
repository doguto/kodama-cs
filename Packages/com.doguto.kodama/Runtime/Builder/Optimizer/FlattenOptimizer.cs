using System.Collections.Generic;

namespace Kodama
{
    // Sequence・SequenceWithMemory・Fallback の子にある同じ種類のノードを、その子たちに置き換える.
    // 子は前から順に実行するので、入れ子を開いても実行順と結果は変わらない
    internal static class FlattenOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrControl control)) return node;

            var children = new List<IrNode>();
            foreach (var child in control.Children)
            {
                if (child is IrControl nested && nested.Kind == control.Kind) children.AddRange(nested.Children);
                else children.Add(child);
            }
            return new IrControl(control.Name, control.Location, control.Kind, children.ToArray());
        }
    }
}
