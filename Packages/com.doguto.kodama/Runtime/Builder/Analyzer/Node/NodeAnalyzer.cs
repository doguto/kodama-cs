using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // 要素を名前で要素ごとの Analyzer に振り分ける. 子の要素は各 Analyzer からここへ戻って再帰する
    internal sealed class NodeAnalyzer
    {
        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用
        public readonly bool Strict;

        public NodeAnalyzer(bool strict)
        {
            Strict = strict;
        }

        public IrNode Analyze(XmlElement element)
        {
            switch (element.Name)
            {
                case "Sequence": return ControlAnalyzer.Analyze(element, IrControlKind.Sequence, this);
                case "SequenceWithMemory": return ControlAnalyzer.Analyze(element, IrControlKind.SequenceWithMemory, this);
                case "Fallback": return ControlAnalyzer.Analyze(element, IrControlKind.Fallback, this);
                case "Parallel": return ControlAnalyzer.AnalyzeParallel(element, this);
                case "ParallelAll": return ControlAnalyzer.AnalyzeParallelAll(element, this);
                case "Inverter": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.Inverter, this);
                case "ForceSuccess": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.ForceSuccess, this);
                case "ForceFailure": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.ForceFailure, this);
                case "KeepRunningUntilFailure": return DecoratorAnalyzer.Analyze(element, IrDecoratorKind.KeepRunningUntilFailure, this);
                case "Repeat":
                case "Retry":
                case "RetryUntilSuccessful":
                case "Timeout":
                case "Delay":
                    return DecoratorAnalyzer.AnalyzeWithParameter(element, this);
                case "If":
                case "While":
                    return IfAnalyzer.Analyze(element, this);
                case "IfElse": return IfElseAnalyzer.Analyze(element, this);
                case "Script": return ScriptAnalyzer.Analyze(element);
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

            if (SwitchAnalyzer.IsSwitch(element.Name)) return SwitchAnalyzer.Analyze(element, this);
            return RegisteredNodeAnalyzer.Analyze(element, this);
        }

        public IrNode AnalyzeOnlyChild(XmlElement element)
        {
            if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> must have exactly one child");
            return Analyze(element.Children[0]);
        }

        public IrNode[] AnalyzeChildren(XmlElement element)
        {
            if (element.Children.Count == 0) throw Error(element, $"<{element.Name}> must have at least one child");
            var children = new IrNode[element.Children.Count];
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = Analyze(element.Children[i]);
            }
            return children;
        }
    }
}
