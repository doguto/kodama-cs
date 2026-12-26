using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Kodama.Editor
{
    internal static class GraphPorts
    {
        // <Variable> の属性. type は int・float・bool・string
        public static List<GraphPort> GetForVariable(string type) => new List<GraphPort>
        {
            new GraphPort("name", GraphPortKind.Value) { IsRequired = true },
            new GraphPort("type", GraphPortKind.Choice) { Choices = new[] { "int", "float", "bool", "string" }, IsRequired = true },
            new GraphPort("initial_value", type == "bool" ? GraphPortKind.Choice : GraphPortKind.Value)
            {
                Choices = type == "bool" ? new[] { "true", "false" } : Array.Empty<string>(),
                Type = type == "int" ? SlotType<long>.Instance : type == "float" ? SlotType<double>.Instance : type == "bool" ? SlotType<bool>.Instance : (SlotType)null,
            },
        };

        // element に書ける属性. 書いてあるが知らない属性も、最後に加える. タイトルに出す id と、子の上に出す case_N は含めない
        public static List<GraphPort> Get(XmlTextElement element)
        {
            var ports = GetKnownPorts(element);
            foreach (var attribute in element.Attributes)
            {
                if (element.Name == "SubTree" && attribute.Name == "id") continue;
                if (SwitchAnalyzer.IsSwitch(element.Name) && attribute.Name.StartsWith("case_", StringComparison.Ordinal)) continue;
                if (ports.Exists(port => port.Name == attribute.Name)) continue;
                ports.Add(CreateUnknown(element, attribute.Name));
            }
            return ports;
        }

        static List<GraphPort> GetKnownPorts(XmlTextElement element)
        {
            switch (element.Name)
            {
                case "Sequence":
                case "SequenceWithMemory":
                case "Fallback":
                case "Inverter":
                case "ForceSuccess":
                case "ForceFailure":
                case "KeepRunningUntilFailure":
                    return new List<GraphPort>();
                case "Parallel":
                    return new List<GraphPort> { Integer("success_count", "-1"), Integer("failure_count", "1") };
                case "ParallelAll":
                    return new List<GraphPort> { Integer("max_failures", "1") };
                case "Repeat":
                    return new List<GraphPort> { RequiredInteger(element, "cycles", "num_cycles") };
                case "Retry":
                case "RetryUntilSuccessful":
                    return new List<GraphPort> { RequiredInteger(element, "attempts", "num_attempts") };
                case "Timeout":
                    return new List<GraphPort> { RequiredInteger(element, "milliseconds", "msec") };
                case "Delay":
                    return new List<GraphPort> { RequiredInteger(element, "milliseconds", "delay_msec") };
                case "If":
                    return new List<GraphPort> { Condition(), Else("Success") };
                case "While":
                    return new List<GraphPort> { Condition(), Else("Failure"), Integer("loop_count", "-1") };
                case "IfElse":
                    return new List<GraphPort> { Condition() };
                case "Script":
                    return new List<GraphPort> { new GraphPort("code", GraphPortKind.Statements) { IsRequired = true } };
                case "SubTree":
                    return new List<GraphPort>();
            }
            if (SwitchAnalyzer.IsSwitch(element.Name)) return new List<GraphPort> { new GraphPort("variable", GraphPortKind.Value) { IsRequired = true, CanBeKey = true } };

            var ports = new List<GraphPort>();
            var schema = ComponentRegistry.GetSchema(element.Name);
            if (schema == null) return ports;
            foreach (var port in schema.Ports)
            {
                ports.Add(Create(port));
            }
            return ports;
        }

        static GraphPort Create(PortSchema schema)
        {
            var type = schema.Type.ValueType;
            var choices = type == typeof(bool) ? new[] { "true", "false" } : type.IsEnum ? Enum.GetNames(type) : null;
            var slot = schema.CreateDefaultSlot();
            return new GraphPort(schema.Name, choices == null || schema.IsOutput ? GraphPortKind.Value : GraphPortKind.Choice)
            {
                Choices = choices ?? Array.Empty<string>(),
                Default = slot == null ? "" : Format(slot.GetType().GetProperty(nameof(Slot<int>.Value)).GetValue(slot)),
                IsRequired = !schema.HasDefault,
                CanBeLiteral = !schema.IsOutput,
                CanBeKey = true,
                Type = schema.Type,
            };
        }

        // SubTree の引数か、知らない属性. 空にすると消える
        static GraphPort CreateUnknown(XmlTextElement element, string name)
        {
            if (element.Name == "SubTree" && name == "_autoremap") return new GraphPort(name, GraphPortKind.Choice) { Choices = new[] { "true", "false" } };
            return new GraphPort(name, GraphPortKind.Value) { CanBeKey = true };
        }

        static GraphPort Condition() => new GraphPort("if", GraphPortKind.Condition) { IsRequired = true };

        static GraphPort Else(string defaultValue) => new GraphPort("else", GraphPortKind.Choice) { Choices = new[] { "Success", "Failure" }, Default = defaultValue };

        static GraphPort Integer(string name, string defaultValue) => new GraphPort(name, GraphPortKind.Value) { Default = defaultValue, Type = SlotType<int>.Instance };

        // alternative は BT.CPP での名前. そちらで書いてあれば、そのまま使う
        static GraphPort RequiredInteger(XmlTextElement element, string name, string alternative)
        {
            if (element.GetAttribute(name) == null && element.GetAttribute(alternative) != null) name = alternative;
            return new GraphPort(name, GraphPortKind.Value) { IsRequired = true, Type = SlotType<int>.Instance };
        }

        // 定義ファイルでの書き方にする
        static string Format(object value)
        {
            switch (value)
            {
                case null: return "";
                case bool boolean: return boolean ? "true" : "false";
                case Vector2 vector: return Join(vector.x, vector.y);
                case Vector3 vector: return Join(vector.x, vector.y, vector.z);
                case Vector4 vector: return Join(vector.x, vector.y, vector.z, vector.w);
                case Quaternion quaternion: return Join(quaternion.x, quaternion.y, quaternion.z, quaternion.w);
                case Color color: return Join(color.r, color.g, color.b, color.a);
                case Enum _: return value.ToString();
                case IFormattable formattable: return formattable.ToString(null, CultureInfo.InvariantCulture);
                default: return value.ToString();
            }
        }

        static string Join(params float[] values) => string.Join(",", Array.ConvertAll(values, value => value.ToString(CultureInfo.InvariantCulture)));
    }
}
