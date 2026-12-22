using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 要素を名前で要素ごとの Analyzer に振り分ける. 子の要素は各 Analyzer からここへ戻って再帰する
    internal static class NodeAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            switch (element.Name)
            {
                case "Sequence": return ControlAnalyzer.Analyze(element, IrControlKind.Sequence, context);
                case "SequenceWithMemory": return ControlAnalyzer.Analyze(element, IrControlKind.SequenceWithMemory, context);
                case "Fallback": return ControlAnalyzer.Analyze(element, IrControlKind.Fallback, context);
                case "Parallel": return ControlAnalyzer.AnalyzeParallel(element, context);
                case "ParallelAll": return ControlAnalyzer.AnalyzeParallelAll(element, context);
                case "Inverter": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.Inverter, context);
                case "ForceSuccess": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.ForceSuccess, context);
                case "ForceFailure": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.ForceFailure, context);
                case "KeepRunningUntilFailure": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.KeepRunningUntilFailure, context);
                case "Repeat":
                case "Retry":
                case "RetryUntilSuccessful":
                case "Timeout":
                case "Delay":
                    return DecoratorAnalyzer.AnalyzeWithParameter(element, context);
                case "If":
                case "While":
                    return IfAnalyzer.Analyze(element, context);
                case "IfElse": return IfElseAnalyzer.Analyze(element, context);
                case "Script": return ScriptAnalyzer.Analyze(element, context);
                case "SubTree": return SubTreeAnalyzer.Analyze(element, context);
                case "ReactiveSequence":
                case "ReactiveFallback":
                    throw Error(element, $"<{element.Name}> was removed: guard the work with <While if=\"...\"> (script functions are called inside the expression)");
                case "Condition":
                    throw Error(element, "<Condition> was removed: use <If if=\"...\" else=\"Failure\"> around the work instead");
                case "Precondition":
                    throw Error(element, "<Precondition> was removed: use <If if=\"...\" else=\"Failure\">");
                case "Tree":
                case "Kodama":
                case "Variable":
                    throw Error(element, $"<{element.Name}> is not allowed here");
            }

            if (SwitchAnalyzer.IsSwitch(element.Name)) return SwitchAnalyzer.Analyze(element, context);
            return RegisteredNodeAnalyzer.Analyze(element, context);
        }

        public static IrNode AnalyzeOnlyChild(XmlElement element, AnalyzerContext context)
        {
            if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> must have exactly one child");
            return Analyze(element.Children[0], context);
        }

        public static IrNode[] AnalyzeChildren(XmlElement element, AnalyzerContext context)
        {
            if (element.Children.Count == 0) throw Error(element, $"<{element.Name}> must have at least one child");
            var children = new IrNode[element.Children.Count];
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = Analyze(element.Children[i], context);
            }
            return children;
        }
    }
}
