using System;

namespace Kodama
{
    internal sealed class ComponentSchema
    {
        public readonly string Name;
        public readonly ComponentCategory Category;
        public readonly PortSchema[] Ports;
        public readonly Func<KodamaComponent> Factory;

        public ComponentSchema(string name, ComponentCategory category, PortSchema[] ports, Func<KodamaComponent> factory)
        {
            Name = name;
            Category = category;
            Ports = ports;
            Factory = factory;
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
