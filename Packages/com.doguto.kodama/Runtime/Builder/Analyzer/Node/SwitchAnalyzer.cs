using System;
using System.Collections.Generic;
using static Kodama.AnalyzerDiagnostics;

namespace Kodama
{
    // <SwitchN variable case_1 .. case_N>. 子は case ごとに 1 つと、最後に default
    internal static class SwitchAnalyzer
    {
        // Switch と SwitchN（N は数）. SwitchLight など、Switch で始まる登録ノードは含めない
        public static bool IsSwitch(string name)
        {
            if (!name.StartsWith("Switch", StringComparison.Ordinal)) return false;
            for (var i = "Switch".Length; i < name.Length; i++)
            {
                if (name[i] < '0' || name[i] > '9') return false;
            }
            return true;
        }

        public static IrNode Analyze(XmlElement element, AnalyzerContext context)
        {
            var digits = element.Name.Substring("Switch".Length);
            var expected = -1;
            if (digits.Length > 0 && (!TryParseInteger(digits, out expected) || expected < 1)) throw Error(element, $"unknown element <{element.Name}>");

            var variable = GetRequiredAttribute(element, "variable");
            var cases = new List<string>();
            for (var number = 1; ; number++)
            {
                var value = element.GetAttributeValue("case_" + number);
                if (value == null) break;
                cases.Add(value);
            }
            foreach (var attribute in element.Attributes)
            {
                var allowed = attribute.Name == "variable";
                for (var number = 1; number <= cases.Count && !allowed; number++)
                {
                    allowed = attribute.Name == "case_" + number;
                }
                if (!allowed) throw Error(element, $"<{element.Name}> has no attribute '{attribute.Name}'");
            }

            if (cases.Count == 0) throw Error(element, $"<{element.Name}> requires case_1");
            if (expected > 0 && cases.Count != expected) throw Error(element, $"<{element.Name}> requires case_1 .. case_{expected}");
            if (element.Children.Count != cases.Count + 1)
            {
                throw Error(element, $"<{element.Name}> needs {cases.Count + 1} children (one per case and a default)");
            }

            var conditions = new ScriptExpression[cases.Count];
            for (var i = 0; i < conditions.Length; i++)
            {
                conditions[i] = ScriptBuilder.BuildCaseCondition(element, variable, cases[i], context);
            }
            return new IrSwitch(element.Name, element.Location, conditions, NodeAnalyzer.AnalyzeChildren(element, context));
        }
    }
}
