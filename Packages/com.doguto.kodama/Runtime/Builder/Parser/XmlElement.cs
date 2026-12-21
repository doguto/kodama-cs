using System.Collections.Generic;

namespace Kodama
{
    internal readonly struct XmlAttribute
    {
        public readonly string Name;
        public readonly string Value;

        // Value の各文字の元の位置. スクリプトのエラー位置を元ファイルに戻すため
        public readonly Location[] ValuePositions;

        public XmlAttribute(string name, string value, Location[] valuePositions)
        {
            Name = name;
            Value = value;
            ValuePositions = valuePositions;
        }
    }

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
