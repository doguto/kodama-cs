using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace Kodama.Editor
{
    // 定義ファイルの XML スキーマをプロジェクト直下に書き出す. Rider や VS Code で補完と検査に使う.
    // 正しい定義ファイルを誤りにしないことを優先し、表せない規則（num_cycles などの別名、SubTree の引数など）は緩くする. それらの誤りは保存時の検査で見つかる
    internal static class XmlSchemaExporter
    {
        const string Path = "kodama.xsd";

        // SwitchN を並べる上限. N に限りがないので、これより多いものは Switch と書く
        const int MaxSwitchCount = 9;

        const string Common = @"<?xml version=""1.0"" encoding=""utf-8""?>
<!-- Tools > Kodama > Export XML Schema で生成. 手で編集しない -->
<xs:schema xmlns:xs=""http://www.w3.org/2001/XMLSchema"">
  <xs:simpleType name=""Key""><xs:restriction base=""xs:string""><xs:pattern value=""\{.*\}""/></xs:restriction></xs:simpleType>
  <xs:simpleType name=""Boolean""><xs:union memberTypes=""Key""><xs:simpleType><xs:restriction base=""xs:string""><xs:enumeration value=""true""/><xs:enumeration value=""false""/><xs:enumeration value=""1""/><xs:enumeration value=""0""/></xs:restriction></xs:simpleType></xs:union></xs:simpleType>
  <xs:simpleType name=""Result""><xs:restriction base=""xs:string""><xs:enumeration value=""Success""/><xs:enumeration value=""Failure""/><xs:enumeration value=""SUCCESS""/><xs:enumeration value=""FAILURE""/></xs:restriction></xs:simpleType>
  <xs:complexType name=""Decorator""><xs:group ref=""Node""/></xs:complexType>
  <xs:complexType name=""Control""><xs:group ref=""Node"" maxOccurs=""unbounded""/></xs:complexType>
  <xs:element name=""Kodama""><xs:complexType><xs:sequence>
    <xs:element name=""Tree"" maxOccurs=""unbounded""><xs:complexType>
      <xs:sequence>
        <xs:element name=""Variable"" minOccurs=""0"" maxOccurs=""unbounded""><xs:complexType>
          <xs:attribute name=""name"" use=""required""/>
          <xs:attribute name=""type"" use=""required""><xs:simpleType><xs:restriction base=""xs:string""><xs:enumeration value=""int""/><xs:enumeration value=""float""/><xs:enumeration value=""bool""/><xs:enumeration value=""string""/></xs:restriction></xs:simpleType></xs:attribute>
          <xs:attribute name=""initial_value""/>
        </xs:complexType></xs:element>
        <xs:group ref=""Node""/>
      </xs:sequence>
      <xs:attribute name=""id"" use=""required""/>
    </xs:complexType></xs:element>
  </xs:sequence></xs:complexType></xs:element>
  <xs:group name=""Node""><xs:choice>
    <xs:element name=""Sequence"" type=""Control""/>
    <xs:element name=""SequenceWithMemory"" type=""Control""/>
    <xs:element name=""Fallback"" type=""Control""/>
    <xs:element name=""Parallel""><xs:complexType><xs:group ref=""Node"" maxOccurs=""unbounded""/><xs:attribute name=""success_count""/><xs:attribute name=""failure_count""/></xs:complexType></xs:element>
    <xs:element name=""ParallelAll""><xs:complexType><xs:group ref=""Node"" maxOccurs=""unbounded""/><xs:attribute name=""max_failures""/></xs:complexType></xs:element>
    <xs:element name=""Inverter"" type=""Decorator""/>
    <xs:element name=""ForceSuccess"" type=""Decorator""/>
    <xs:element name=""ForceFailure"" type=""Decorator""/>
    <xs:element name=""KeepRunningUntilFailure"" type=""Decorator""/>
    <xs:element name=""Repeat""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""cycles""/><xs:attribute name=""num_cycles""/></xs:complexType></xs:element>
    <xs:element name=""Retry""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""attempts""/><xs:attribute name=""num_attempts""/></xs:complexType></xs:element>
    <xs:element name=""RetryUntilSuccessful""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""attempts""/><xs:attribute name=""num_attempts""/></xs:complexType></xs:element>
    <xs:element name=""Timeout""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""milliseconds""/><xs:attribute name=""msec""/></xs:complexType></xs:element>
    <xs:element name=""Delay""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""milliseconds""/><xs:attribute name=""delay_msec""/></xs:complexType></xs:element>
    <xs:element name=""If""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""if"" use=""required""/><xs:attribute name=""else"" type=""Result""/></xs:complexType></xs:element>
    <xs:element name=""While""><xs:complexType><xs:group ref=""Node""/><xs:attribute name=""if"" use=""required""/><xs:attribute name=""else"" type=""Result""/><xs:attribute name=""loop_count""/></xs:complexType></xs:element>
    <xs:element name=""IfElse""><xs:complexType><xs:group ref=""Node"" minOccurs=""2"" maxOccurs=""2""/><xs:attribute name=""if"" use=""required""/></xs:complexType></xs:element>
    <xs:element name=""Script""><xs:complexType><xs:attribute name=""code"" use=""required""/></xs:complexType></xs:element>
    <xs:element name=""SubTree""><xs:complexType><xs:attribute name=""id"" use=""required""/><xs:attribute name=""_autoremap""><xs:simpleType><xs:restriction base=""xs:string""><xs:enumeration value=""true""/><xs:enumeration value=""false""/></xs:restriction></xs:simpleType></xs:attribute><xs:anyAttribute processContents=""skip""/></xs:complexType></xs:element>
    <xs:element name=""Switch""><xs:complexType><xs:group ref=""Node"" minOccurs=""2"" maxOccurs=""unbounded""/><xs:attribute name=""variable"" use=""required""/><xs:attribute name=""case_1"" use=""required""/><xs:anyAttribute processContents=""skip""/></xs:complexType></xs:element>
";

        [MenuItem("Tools/Kodama/Export XML Schema")]
        static void Export()
        {
            File.WriteAllText(Path, CreateSchema());
            Debug.Log($"Exported {System.IO.Path.GetFullPath(Path)}");
        }

        // 一度書き出したら、ノードやポートを変えるたびに合わせる. ノードの登録も読み込み時に行われるので、それが済んでから
        [InitializeOnLoadMethod]
        static void UpdateOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Path)) return;
                var schema = CreateSchema();
                if (File.ReadAllText(Path) != schema) File.WriteAllText(Path, schema);
            };
        }

        internal static string CreateSchema()
        {
            var text = new StringBuilder(Common);
            for (var count = 1; count <= MaxSwitchCount; count++)
            {
                text.Append($"    <xs:element name=\"Switch{count}\"><xs:complexType><xs:group ref=\"Node\" minOccurs=\"{count + 1}\" maxOccurs=\"{count + 1}\"/><xs:attribute name=\"variable\" use=\"required\"/>");
                for (var number = 1; number <= count; number++)
                {
                    text.Append($"<xs:attribute name=\"case_{number}\" use=\"required\"/>");
                }
                text.Append("</xs:complexType></xs:element>\n");
            }

            foreach (var component in ComponentRegistry.Components.OrderBy(component => component.Name, StringComparer.Ordinal))
            {
                // スクリプト関数は要素にならない
                if (component.Category == ComponentCategory.ScriptFunction) continue;
                // : を含むなど、スキーマに書けない名前
                if (XmlConvert.EncodeLocalName(component.Name) != component.Name) continue;
                // 組み込みと同じ名前は、組み込みとして読まれる
                if (Common.Contains($"<xs:element name=\"{component.Name}\"") || SwitchAnalyzer.IsSwitch(component.Name)) continue;

                text.Append($"    <xs:element name=\"{component.Name}\"><xs:complexType>");
                if (component.Category == ComponentCategory.Decorator) text.Append("<xs:group ref=\"Node\"/>");
                if (component.Category == ComponentCategory.Control) text.Append("<xs:group ref=\"Node\" maxOccurs=\"unbounded\"/>");
                foreach (var port in component.Ports)
                {
                    var use = port.HasDefault ? "" : " use=\"required\"";
                    var type = port.Type.ValueType;
                    if (port.IsOutput)
                    {
                        text.Append($"<xs:attribute name=\"{port.Name}\" type=\"Key\"{use}/>");
                    }
                    else if (type == typeof(bool))
                    {
                        text.Append($"<xs:attribute name=\"{port.Name}\" type=\"Boolean\"{use}/>");
                    }
                    else if (type.IsEnum)
                    {
                        var values = string.Concat(Enum.GetNames(type).Select(name => $"<xs:enumeration value=\"{name}\"/>"));
                        text.Append($"<xs:attribute name=\"{port.Name}\"{use}><xs:simpleType><xs:union memberTypes=\"Key\"><xs:simpleType><xs:restriction base=\"xs:string\">{values}</xs:restriction></xs:simpleType></xs:union></xs:simpleType></xs:attribute>");
                    }
                    else
                    {
                        text.Append($"<xs:attribute name=\"{port.Name}\"{use}/>");
                    }
                }
                text.Append("</xs:complexType></xs:element>\n");
            }
            return text.Append("  </xs:choice></xs:group>\n</xs:schema>\n").ToString();
        }
    }
}
