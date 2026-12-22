using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <SubTree id>. 呼び出し先の展開済みの木を複製し、キーを呼び出しごとの非公開キーに付け替えて埋め込む
    internal static class SubTreeAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            var id = GetRequiredAttribute(element, "id");
            CheckAttributes(element, "id");
            if (element.Children.Count != 0) throw Error(element, "<SubTree> must not have children");

            var globalContext = context.GlobalContext;
            if (globalContext.CallStack.Contains(id)) throw Error(element, $"recursive SubTree '{id}'");
            if (!globalContext.Definitions.TryGetValue(id, out var definition)) throw Error(element, $"unknown tree '{id}'");
            var callee = TreeAnalyzer.Analyze(id, definition, globalContext);

            // 非公開キーの接頭辞は、id と id ごとの呼び出し回数で作る
            context.Calls.TryGetValue(id, out var calls);
            context.Calls[id] = ++calls;
            var prefix = id + "#" + calls + "/";

            foreach (var pair in callee.Keys)
            {
                context.InlinedKeys.Add(prefix + pair.Key, pair.Value);
            }
            foreach (var variable in callee.Variables)
            {
                context.InlinedVariables.Add(new IrVariable(prefix + variable.Name, variable.Type, variable.InitialValue, variable.Location));
            }
            return NodeRemapper.Remap(callee.Root, key => prefix + key, id + "/");
        }
    }
}
