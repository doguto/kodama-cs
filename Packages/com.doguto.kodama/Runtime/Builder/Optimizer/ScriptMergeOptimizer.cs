using System.Collections.Generic;

namespace Kodama
{
    // Sequence・SequenceWithMemory で隣り合う Script を 1 つにまとめる. Script はいつもその場で Success になるので、
    // 文を続けて実行しても結果は変わらない. Fallback は最初の Script の Success で終わるので、まとめない
    internal static class ScriptMergeOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrControl control)) return node;
            if (control.Kind != IrControlKind.Sequence && control.Kind != IrControlKind.SequenceWithMemory) return node;

            var children = new List<IrNode>();
            IrScript previous = null;
            foreach (var child in control.Children)
            {
                var script = child as IrScript;
                if (script != null && previous != null)
                {
                    previous.Statements.AddRange(script.Statements);
                    continue;
                }
                children.Add(child);
                previous = script;
            }
            return new IrControl(control.Name, control.Location, control.Kind, children.ToArray());
        }
    }
}
