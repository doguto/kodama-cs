using System;
using System.Collections.Generic;

namespace Kodama
{
    // Sequence・Fallback の中で続けて並ぶ、すぐ終わる子を SyncSequence・SyncFallback にまとめる.
    // まとめたノードは子を strand に積まないので、子ごとの出入りがなくなる
    internal static class SyncGroupOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrControl control)) return node;
            if (control.Kind != IrControlKind.Sequence && control.Kind != IrControlKind.Fallback) return node;

            var children = control.Children;
            var syncKind = control.Kind == IrControlKind.Sequence ? IrControlKind.SyncSequence : IrControlKind.SyncFallback;
            if (Array.TrueForAll(children, IsSync)) return new IrControl(control.Name, control.Location, syncKind, children);

            // 2 つ以上続くところだけまとめる
            var grouped = new List<IrNode>();
            for (var first = 0; first < children.Length;)
            {
                var last = first;
                while (last < children.Length && IsSync(children[last])) last++;

                if (last - first < 2)
                {
                    grouped.Add(children[first]);
                    first++;
                    continue;
                }

                var syncChildren = new ArraySegment<IrNode>(children, first, last - first).ToArray();
                grouped.Add(new IrControl(control.Name, children[first].Location, syncKind, syncChildren));
                first = last;
            }
            return new IrControl(control.Name, control.Location, control.Kind, grouped.ToArray());
        }

        // Running を返さず、入ったその場で終わるノードか
        static bool IsSync(IrNode node) => node switch
        {
            IrScript _ => true,
            IrConstant _ => true,
            IrAction action => ComponentRegistry.GetSchema(action.Type).Category == ComponentCategory.SyncAction,
            IrControl control => control.Kind == IrControlKind.SyncSequence || control.Kind == IrControlKind.SyncFallback,
            _ => false,
        };
    }
}
