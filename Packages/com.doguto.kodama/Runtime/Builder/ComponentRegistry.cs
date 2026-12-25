using System;
using System.Collections.Generic;

namespace Kodama
{
    // 組み込みの葉は最初から入っている. ほかの登録コードは Source Generator が [KodamaNode] から生成する
    public static class ComponentRegistry
    {
        static readonly Dictionary<string, ComponentSchema> Schemas = new Dictionary<string, ComponentSchema>
        {
            ["AlwaysSuccess"] = new ComponentSchema("AlwaysSuccess", ComponentCategory.SyncAction, new PortSchema[0], () => new AlwaysSuccessNode()),
            ["AlwaysFailure"] = new ComponentSchema("AlwaysFailure", ComponentCategory.SyncAction, new PortSchema[0], () => new AlwaysFailureNode()),
            ["Sleep"] = new ComponentSchema("Sleep", ComponentCategory.Action, SleepNode.KodamaPorts, () => new SleepNode()),
            ["Wait"] = new ComponentSchema("Wait", ComponentCategory.Action, SleepNode.KodamaPorts, () => new SleepNode()),
        };

        // 別の型が同じ名前を使うとエラー.
        // 同じ型の再登録は許す. Editor の Play 開始時や、ドメインのリロードなしで Play し直すと登録が再び走るため.
        // KodamaPorts は型ごとに 1 つなので、同じ型かどうかはそれで分かる
        // readsOnlyPorts は、ScriptFunction の結果が入力ポートの値だけで決まるとき true. 値が変わるまで評価を省く
        public static void Add(string name, ComponentCategory category, PortSchema[] ports, Func<KodamaComponent> factory, bool readsOnlyPorts = false)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            if (category == ComponentCategory.ScriptFunction)
            {
                // 式は値を返すだけで、副作用を持たない
                foreach (var port in ports)
                {
                    if (port.IsOutput) throw new ArgumentException($"script function '{name}' cannot have the output port '{port.Name}'");
                }
            }
            if (Schemas.TryGetValue(name, out var current))
            {
                if (current.Ports == ports) return;
                throw new ArgumentException($"'{name}' is already added");
            }
            Schemas.Add(name, new ComponentSchema(name, category, ports, factory, readsOnlyPorts));
        }

        internal static IEnumerable<ComponentSchema> Components => Schemas.Values;

        // 無ければ null
        internal static ComponentSchema GetSchema(string name) => Schemas.TryGetValue(name, out var schema) ? schema : null;
    }
}
