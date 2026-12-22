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

        // ツリーの中身では '@' を使えない
        public static void CheckRootKeys(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    if (KeyNotation.IsRootKey(variable.Name)) throw new KodamaBuildException(variable.Location, RootKeyMessage);
                    break;
                case ScriptCallExpression call:
                    foreach (var argument in call.Arguments)
                    {
                        if (argument.IsKey && KeyNotation.IsRootKey(argument.Text)) throw new KodamaBuildException(argument.Location, RootKeyMessage);
                    }
                    break;
                case ScriptUnaryExpression unary:
                    CheckRootKeys(unary.Operand);
                    break;
                case ScriptBinaryExpression binary:
                    CheckRootKeys(binary.Left);
                    CheckRootKeys(binary.Right);
                    break;
                case ScriptTernaryExpression ternary:
                    CheckRootKeys(ternary.Condition);
                    CheckRootKeys(ternary.WhenTrue);
                    CheckRootKeys(ternary.WhenFalse);
                    break;
            }
        }
    }
}
