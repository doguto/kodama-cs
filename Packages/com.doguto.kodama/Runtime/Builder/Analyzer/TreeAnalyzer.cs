using System.Collections.Generic;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Tree> 1 つを解析する. <Variable> を先に並べ、ノードは 1 つだけ
    internal static class TreeAnalyzer
    {
        // 解析済みならそれを返す
        public static IrTree Analyze(string id, XmlElement tree, GlobalAnalyzerContext globalContext)
        {
            if (globalContext.Trees.TryGetValue(id, out var analyzed)) return analyzed;
            globalContext.CallStack.Add(id);

            var variables = new List<IrVariable>();
            XmlElement body = null;
            foreach (var element in tree.Children)
            {
                if (element.Name == "Variable")
                {
                    if (body != null) throw Error(element, $"<Variable> must come before the node of <Tree id=\"{id}\">");
                    var variable = VariableAnalyzer.Analyze(element);
                    foreach (var defined in variables)
                    {
                        if (defined.Name == variable.Name) throw Error(element, $"duplicate <Variable {variable.Name}>");
                    }
                    variables.Add(variable);
                    continue;
                }

                if (body != null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");
                body = element;
            }
            if (body == null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");

            var context = new AnalyzerContext(globalContext);
            var root = NodeAnalyzer.Analyze(body, context);

            // ポートで型の決まったキー・<Variable>・SubTree の引数をもとに、スクリプトだけが使うキーの型を推論して表に加える
            var keys = context.Keys;
            var environment = new Dictionary<string, ScriptVariableType>();
            var declared = new Dictionary<string, Location>();
            foreach (var pair in keys)
            {
                if (pair.Value.Type == null || !context.ScriptVariables.TryGetValue(pair.Key, out var location)) continue;
                var type = GetScriptType(pair.Value.Type);
                if (type == ScriptType.Unknown) throw new KodamaBuildException(location, $"'{pair.Key}' is {pair.Value.Type.ValueType}, which scripts cannot use");
                environment.Add(pair.Key, new ScriptVariableType(type, true));
            }
            foreach (var variable in variables)
            {
                if (keys.TryGetValue(variable.Name, out var key) && key.Type != null && GetScriptType(key.Type) != variable.Type)
                {
                    throw new KodamaBuildException(
                        variable.Location,
                        $"<Variable {variable.Name}> is declared {ScriptTypeChecker.GetName(variable.Type)}, but it is {key.Type.ValueType} in {key.Location}");
                }
                environment[variable.Name] = new ScriptVariableType(variable.Type, true);
                declared[variable.Name] = variable.Location;
            }
            foreach (var use in context.ScriptUses)
            {
                var head = $"'{use.Name}' is {ScriptTypeChecker.GetName(use.Type)} here";
                if (keys.TryGetValue(use.Name, out var key) && key.Type != null && GetScriptType(key.Type) != use.Type)
                {
                    throw new KodamaBuildException(use.Location, $"{head}, but it is {key.Type.ValueType} in {key.Location}");
                }
                if (environment.TryGetValue(use.Name, out var previous) && previous.Type != use.Type)
                {
                    throw new KodamaBuildException(use.Location, $"{head}, but it is {ScriptTypeChecker.GetName(previous.Type)} in {declared[use.Name]}");
                }
                environment[use.Name] = new ScriptVariableType(use.Type, true);
                declared[use.Name] = use.Location;
            }

            ScriptTypeChecker.Infer(context.Conditions, context.Scripts, environment, context.Strict);

            // ポートで型の決まらないキーは、スクリプトの値の型（long・double・bool・string）のスロットにする. 推論でも決まらなければ型は null
            foreach (var variable in variables)
            {
                if (!keys.TryGetValue(variable.Name, out var key) || key.Type == null) keys[variable.Name] = new IrKey(GetSlotType(variable.Type), false, key.Written, variable.Location);
            }
            foreach (var use in context.ScriptUses)
            {
                var known = keys.TryGetValue(use.Name, out var key);
                if (key.Type == null) keys[use.Name] = new IrKey(GetSlotType(use.Type), false, key.Written || use.Written, known ? key.Location : use.Location);
                else if (use.Written) keys[use.Name] = new IrKey(key.Type, key.Exact, true, key.Location);
            }
            foreach (var pair in context.ScriptVariables)
            {
                var known = keys.TryGetValue(pair.Key, out var key);
                if (key.Type != null) continue;
                var type = environment.TryGetValue(pair.Key, out var variable) && variable.Type != ScriptType.Unknown ? GetSlotType(variable.Type) : null;
                keys[pair.Key] = new IrKey(type, false, key.Written, known ? key.Location : pair.Value);
            }
            foreach (var name in context.WrittenByScripts)
            {
                var key = keys[name];
                keys[name] = new IrKey(key.Type, key.Exact, true, key.Location);
            }

            var allKeys = new Dictionary<string, IrKey>(keys);
            foreach (var pair in context.InlinedKeys)
            {
                AnalyzerContext.MergeKey(allKeys, pair.Key, pair.Value);
            }
            variables.AddRange(context.InlinedVariables);

            analyzed = new IrTree(root, variables.ToArray(), keys, allKeys);
            globalContext.CallStack.RemoveAt(globalContext.CallStack.Count - 1);
            globalContext.Trees.Add(id, analyzed);
            return analyzed;
        }

        internal static ScriptType GetScriptType(SlotType slotType)
        {
            var type = slotType.ValueType;
            if (type == typeof(int) || type == typeof(long)) return ScriptType.Integer;
            if (type == typeof(float) || type == typeof(double)) return ScriptType.Float;
            if (type == typeof(bool)) return ScriptType.Boolean;
            if (type == typeof(string)) return ScriptType.String;
            return ScriptType.Unknown;
        }

        static SlotType GetSlotType(ScriptType type) => type switch
        {
            ScriptType.Integer => SlotType<long>.Instance,
            ScriptType.Float => SlotType<double>.Instance,
            ScriptType.Boolean => SlotType<bool>.Instance,
            _ => SlotType<string>.Instance,
        };
    }
}
