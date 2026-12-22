using System.Collections.Generic;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <Tree> 1 つを解析する. <Variable> を先に並べ、ノードは 1 つだけ
    internal static class TreeAnalyzer
    {
        public static IrTree Analyze(string id, XmlElement tree, bool strict)
        {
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

            var context = new AnalyzerContext(strict);
            var root = NodeAnalyzer.Analyze(body, context);
            InferKeyTypes(variables, context);
            return new IrTree(root, variables.ToArray(), context.Keys);
        }

        // ポートで型の決まったキーと <Variable> から、スクリプトだけが使うキーの型を推論して表に足す
        static void InferKeyTypes(List<IrVariable> variables, AnalyzerContext context)
        {
            var keys = context.Keys;
            var environment = new Dictionary<string, ScriptVariableType>();
            foreach (var pair in keys)
            {
                var type = GetScriptType(pair.Value.Type);
                if (!context.ScriptVariables.TryGetValue(pair.Key, out var location)) continue;
                if (type == ScriptType.Unknown) throw new KodamaBuildException(location, $"'{pair.Key}' is {pair.Value.Type.ValueType}, which scripts cannot use");
                environment.Add(pair.Key, new ScriptVariableType(type, true));
            }
            foreach (var variable in variables)
            {
                if (keys.TryGetValue(variable.Name, out var key) && GetScriptType(key.Type) != variable.Type)
                {
                    throw new KodamaBuildException(
                        variable.Location,
                        $"<Variable {variable.Name}> is declared {ScriptTypeChecker.GetName(variable.Type)}, but it is {key.Type.ValueType} in {key.Location}");
                }
                environment[variable.Name] = new ScriptVariableType(variable.Type, true);
            }

            ScriptTypeChecker.Infer(context.Conditions, context.Scripts, environment, context.Strict);

            // スクリプトだけが使うキーは、スクリプトの値の型（long・double・bool・string）のスロットにする
            foreach (var variable in variables)
            {
                if (!keys.ContainsKey(variable.Name)) keys.Add(variable.Name, new IrKey(GetSlotType(variable.Type), variable.Location));
            }
            foreach (var pair in environment)
            {
                if (pair.Value.Type == ScriptType.Unknown || keys.ContainsKey(pair.Key)) continue;
                keys.Add(pair.Key, new IrKey(GetSlotType(pair.Value.Type), context.ScriptVariables[pair.Key]));
            }
        }

        static ScriptType GetScriptType(SlotType slotType)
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
