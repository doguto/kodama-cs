using System;
using System.Globalization;

namespace Kodama
{
    // Analyzer が共通で使う検査とエラー
    internal static class AnalyzerDiagnostics
    {
        public const string RootKeyMessage = "'@' can only be used in SubTree arguments";

        public static KodamaBuildException Error(XmlElement element, string message) => new KodamaBuildException(element.Location, message);

        public static string GetRequiredAttribute(XmlElement element, string name) =>
            element.GetAttributeValue(name) ?? throw Error(element, $"<{element.Name}> requires '{name}'");

        // names 以外の属性をエラーにする
        public static void CheckAttributes(XmlElement element, params string[] names)
        {
            foreach (var attribute in element.Attributes)
            {
                if (Array.IndexOf(names, attribute.Name) < 0) throw Error(element, $"<{element.Name}> has no attribute '{attribute.Name}'");
            }
        }

        public static bool TryParseInteger(string text, out int value) => int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        // description は "port 'x' of Name" の形
        public static void CheckLiteral(Location location, string description, SlotType type, string text)
        {
            if (!type.CanReadLiteral) throw new KodamaBuildException(location, $"{description} is {type.ValueType}, which cannot be written as a literal");
            if (type.CreateLiteralSlot(text) == null) throw new KodamaBuildException(location, $"{description}: cannot read '{text}' as {type.ValueType}");
        }
    }
}
