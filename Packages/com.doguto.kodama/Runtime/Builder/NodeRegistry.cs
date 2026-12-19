using System;
using System.Collections.Generic;

namespace Kodama
{
    // 登録コードは Source Generator が [KodamaNode] から生成する
    public static class NodeRegistry
    {
        static readonly Dictionary<string, NodeSchema> Schemas = new Dictionary<string, NodeSchema>();

        // 別の型が同じ名前を使うとエラー.
        // 同じ型の再登録は許す. Editor の Play 開始時や、ドメインのリロードなしで Play し直すと登録が再び走るため.
        // KodamaPorts は型ごとに 1 つなので、同じ型かどうかはそれで分かる
        public static void Add(string name, NodeCategory category, PortSchema[] ports, Func<KodamaComponent> factory)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            if (Schemas.TryGetValue(name, out var current))
            {
                if (current.Ports == ports) return;
                throw new ArgumentException($"node '{name}' is already added");
            }
            Schemas.Add(name, new NodeSchema(name, category, ports, factory));
        }

        // 無ければ null
        internal static NodeSchema GetSchema(string name) => Schemas.TryGetValue(name, out var schema) ? schema : null;
    }
}
