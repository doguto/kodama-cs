using System.Collections.Generic;

namespace Kodama
{
    internal sealed class XmlElement
    {
        public readonly string Name;
        public readonly Location Location;
        public readonly List<XmlAttribute> Attributes = new List<XmlAttribute>();
        public readonly List<XmlElement> Children = new List<XmlElement>();

        public XmlElement(string name, Location location)
        {
            Name = name;
            Location = location;
        }

        // 無ければ null
        public string GetAttributeValue(string name)
        {
            foreach (var attribute in Attributes)
            {
                if (attribute.Name == name) return attribute.Value;
            }

            return null;
        }

        // 無ければ null
        public Location[] GetValuePositions(string name)
        {
            foreach (var attribute in Attributes)
            {
                if (attribute.Name == name) return attribute.ValuePositions;
            }

            return null;
        }
    }
}
