using System.Collections.Generic;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <SubTree id 引数...>. 呼び出し先の展開済みの木を複製して埋め込む. キーは、引数に書いたキーかリテラル、または呼び出しごとの非公開キーに付け替える
    internal static class SubTreeAnalyzer
    {
        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            var id = GetRequiredAttribute(element, "id");
            if (element.Children.Count != 0) throw Error(element, "<SubTree> must not have children");

            var globalContext = context.GlobalContext;
            if (globalContext.CallStack.Contains(id)) throw Error(element, $"recursive SubTree '{id}'");
            if (!globalContext.Definitions.TryGetValue(id, out var definition)) throw Error(element, $"unknown tree '{id}'");
            var callee = TreeAnalyzer.Analyze(id, definition, globalContext);

            // 非公開キーの接頭辞は、id と id ごとの呼び出し回数で作る
            context.Calls.TryGetValue(id, out var calls);
            context.Calls[id] = ++calls;
            var prefix = id + "#" + calls + "/";

            // 引数を呼び出し先のシグネチャで検査し、つないだキーを呼び出し側に記録する
            var signature = callee.Signature;
            var arguments = new Dictionary<string, string>();
            var autoremap = false;
            foreach (var attribute in element.Attributes)
            {
                var name = attribute.Name;
                var value = attribute.Value;
                if (name == "id") continue;
                if (name == "_autoremap")
                {
                    if (value != "true" && value != "false") throw Error(element, "_autoremap must be true or false");
                    autoremap = value == "true";
                    continue;
                }

                if (!signature.TryGetValue(name, out var key)) throw Error(element, $"tree '{id}' has no key '{name}'");
                arguments.Add(name, value);
                if (KeyNotation.IsKey(value))
                {
                    var target = KeyNotation.GetKeyName(value);
                    if (KeyNotation.IsRootKey(target)) throw Error(element, "root keys in SubTree arguments are not supported yet");
                    AddUse(context, target, key, element.Location);
                    continue;
                }

                var description = $"key '{name}' of tree '{id}'";
                if (key.Written) throw Error(element, $"cannot pass the literal '{value}' to {description}, which the tree writes");
                if (key.Type != null) CheckLiteral(element.Location, description, key.Type, value);
            }

            // BT.CPP と同じく、_ で始まるキーは _autoremap でもつながない
            if (autoremap)
            {
                foreach (var pair in signature)
                {
                    if (arguments.ContainsKey(pair.Key) || pair.Key[0] == '_') continue;
                    AddUse(context, pair.Key, pair.Value, element.Location);
                }
            }

            string Resolve(string key)
            {
                if (!signature.ContainsKey(key)) return "{" + prefix + key + "}";
                if (arguments.TryGetValue(key, out var argument)) return argument;
                if (autoremap && key[0] != '_') return "{" + key + "}";
                return "{" + prefix + key + "}";
            }

            foreach (var pair in callee.Keys)
            {
                var resolved = Resolve(pair.Key);
                if (KeyNotation.IsKey(resolved)) AnalyzerContext.MergeKey(context.InlinedKeys, KeyNotation.GetKeyName(resolved), pair.Value);
            }

            // 引数につながった <Variable> は引き継がない. 初期値は呼び出し側が決める
            foreach (var variable in callee.Variables)
            {
                var name = prefix + variable.Name;
                if (Resolve(variable.Name) == "{" + name + "}") context.InlinedVariables.Add(new IrVariable(name, variable.Type, variable.InitialValue, variable.Location));
            }
            return new NodeRemapper(Resolve, signature, id + "/").Remap(callee.Root);
        }

        // 呼び出し側のキー name を、呼び出し先のキー key につないだものとして記録する
        static void AddUse(AnalyzerContext context, string name, IrKey key, Location location)
        {
            if (key.Exact || key.Type == null) context.AddKey(name, key.Type, key.Written, location);
            else context.ScriptUses.Add(new ScriptUse(name, TreeAnalyzer.GetScriptType(key.Type), key.Written, location));
        }
    }
}
