using System;

namespace Kodama
{
    internal sealed class NodeSchema
    {
        public readonly string Name;
        public readonly NodeCategory Category;
        public readonly PortSchema[] Ports;
        public readonly Func<KodamaComponent> Factory;

        public NodeSchema(string name, NodeCategory category, PortSchema[] ports, Func<KodamaComponent> factory)
        {
            Name = name;
            Category = category;
            Ports = ports;
            Factory = factory;
        }
    }
}
