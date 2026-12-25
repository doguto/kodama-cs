using System;

namespace Kodama
{
    internal sealed class ComponentSchema
    {
        public readonly string Name;
        public readonly ComponentCategory Category;
        public readonly PortSchema[] Ports;
        public readonly Func<KodamaComponent> Factory;

        // ScriptFunction の結果が、入力ポートの値だけで決まる
        public readonly bool ReadsOnlyPorts;

        public ComponentSchema(string name, ComponentCategory category, PortSchema[] ports, Func<KodamaComponent> factory, bool readsOnlyPorts = false)
        {
            Name = name;
            Category = category;
            Ports = ports;
            Factory = factory;
            ReadsOnlyPorts = readsOnlyPorts;
        }

        // 無ければ null
        public PortSchema GetPort(string name)
        {
            foreach (var port in Ports)
            {
                if (port.Name == name) return port;
            }
            return null;
        }
    }
}
