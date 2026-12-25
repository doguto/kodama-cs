namespace Kodama.Editor
{
    internal static class GraphNodeKinds
    {
        public static GraphNodeKind Get(string name)
        {
            switch (name)
            {
                case "Sequence":
                case "SequenceWithMemory":
                case "Fallback":
                case "Parallel":
                case "ParallelAll":
                case "IfElse":
                    return GraphNodeKind.Control;
                case "Inverter":
                case "ForceSuccess":
                case "ForceFailure":
                case "KeepRunningUntilFailure":
                case "Repeat":
                case "Retry":
                case "RetryUntilSuccessful":
                case "Timeout":
                case "Delay":
                case "If":
                case "While":
                    return GraphNodeKind.Decorator;
                case "Script": return GraphNodeKind.Action;
                case "SubTree": return GraphNodeKind.SubTree;
            }
            if (SwitchAnalyzer.IsSwitch(name)) return GraphNodeKind.Control;

            switch (ComponentRegistry.GetSchema(name)?.Category)
            {
                case ComponentCategory.Action:
                case ComponentCategory.SyncAction:
                    return GraphNodeKind.Action;
                case ComponentCategory.Decorator: return GraphNodeKind.Decorator;
                case ComponentCategory.Control: return GraphNodeKind.Control;

                // ScriptFunction は要素に書けない
                default: return GraphNodeKind.Unknown;
            }
        }
    }
}
