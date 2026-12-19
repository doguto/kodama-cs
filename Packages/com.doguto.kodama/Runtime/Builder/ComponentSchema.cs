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
    }
}
