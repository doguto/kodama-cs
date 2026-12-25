using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Schema;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class XmlSchemaExporterTests
    {
        enum Gait
        {
            Walk,
            Run,
        }

        static readonly PortSchema[] movePorts =
        {
            PortSchema.In<int>("target"),
            PortSchema.In<bool>("fast", false),
            PortSchema.In("gait", Gait.Walk),
            PortSchema.Out<float>("distance"),
        };

        static readonly PortSchema[] noPorts = new PortSchema[0];

        XmlReaderSettings settings;

        [OneTimeSetUp]
        public void CreateSettings()
        {
            ComponentRegistry.Add("Schema.Move", ComponentCategory.Action, movePorts, () => new AlwaysSuccessNode());
            ComponentRegistry.Add("Schema.Guard", ComponentCategory.Decorator, noPorts, () => new InverterNode());
            ComponentRegistry.Add("Schema.Select", ComponentCategory.Control, noPorts, () => new SequenceNode());
            ComponentRegistry.Add("Schema.IsNear", ComponentCategory.ScriptFunction, noPorts, () => new AlwaysSuccessNode());
            ComponentRegistry.Add("Schema:Colon", ComponentCategory.Action, noPorts, () => new AlwaysSuccessNode());
            ComponentRegistry.Add("FuzzAction", ComponentCategory.Action, FuzzAction.KodamaPorts, () => new FuzzAction());
            ComponentRegistry.Add("FuzzSyncAction", ComponentCategory.SyncAction, FuzzSyncAction.KodamaPorts, () => new FuzzSyncAction());
            ComponentRegistry.Add("FuzzWriter", ComponentCategory.Action, FuzzWriter.KodamaPorts, () => new FuzzWriter());

            settings = new XmlReaderSettings { ValidationType = ValidationType.Schema };
            settings.Schemas.Add(null, XmlReader.Create(new StringReader(XmlSchemaExporter.CreateSchema())));
        }

        void Validate(string xml)
        {
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            while (reader.Read())
            {
            }
        }

        const string Move = "<Schema.Move target='1' distance='{d}'/>";

        [TestCase(Move)]
        [TestCase("<Schema.Move target='{t}' fast='true' gait='Run' distance='{d}'/>")]
        [TestCase("<Schema.Move target='1' fast='{f}' gait='{g}' distance='{d}'/>")]
        [TestCase("<Schema.Guard>" + Move + "</Schema.Guard>")]
        [TestCase("<Schema.Select>" + Move + Move + "</Schema.Select>")]
        [TestCase("<Repeat num_cycles='3'>" + Move + "</Repeat>")]
        [TestCase("<Retry num_attempts='3'>" + Move + "</Retry>")]
        [TestCase("<RetryUntilSuccessful attempts='3'>" + Move + "</RetryUntilSuccessful>")]
        [TestCase("<Timeout msec='3'>" + Move + "</Timeout>")]
        [TestCase("<Delay delay_msec='3'>" + Move + "</Delay>")]
        [TestCase("<If if='true' else='FAILURE'>" + Move + "</If>")]
        [TestCase("<Variable name='v' type='int'/><Switch variable='{v}' case_1='1' case_2='2'>" + Move + Move + Move + "</Switch>")]
        [TestCase("<Variable name='v' type='int'/><Switch1 variable='{v}' case_1='1'>" + Move + Move + "</Switch1>")]
        [TestCase("<SubTree id='Other' speed='3' _autoremap='true'/>")]
        [TestCase("<Variable name='a' type='int'/><Variable name='b' type='string' initial_value='x'/>" + Move)]
        [TestCase("<Sleep milliseconds='10'/>")]
        public void AcceptsWhatTheAnalyzerAccepts(string body)
        {
            var xml = "<Kodama xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xsi:noNamespaceSchemaLocation='../kodama.xsd'>"
                + $"<Tree id='Main'>{body}</Tree>"
                + "<Tree id='Other'><Variable name='speed' type='int'/><If if='speed > 1'><AlwaysSuccess/></If></Tree></Kodama>";
            new Analyzer(true).Check(new[] { XmlParser.Parse(xml, "t.xml") });
            Assert.DoesNotThrow(() => Validate(xml));
        }

        [Test]
        public void AcceptsRandomTrees()
        {
            var variables = string.Concat(Enumerable.Range(0, FuzzTreeGenerator.KeyCount).Select(key => $"<Variable name='k{key}' type='int'/>"));
            for (var seed = 0; seed < 300; seed++)
            {
                var xml = $"<Kodama><Tree id='M'>{variables}{new FuzzTreeGenerator(seed).Generate(6).ToXml()}</Tree></Kodama>";
                Assert.DoesNotThrow(() => Validate(xml), $"seed {seed}: {xml}");
            }
        }

        [TestCase("")]
        [TestCase(Move + Move)]
        [TestCase("<Schema.Mvoe/>")]
        [TestCase("<Schema.IsNear/>")]
        [TestCase("<Schema.Move distance='{d}'/>")]
        [TestCase("<Schema.Move target='1' distance='{d}' speed='1'/>")]
        [TestCase("<Schema.Move target='1' distance='3'/>")]
        [TestCase("<Schema.Move target='1' fast='yes' distance='{d}'/>")]
        [TestCase("<Schema.Move target='1' gait='run' distance='{d}'/>")]
        [TestCase("<Schema.Move target='1' distance='{d}'>" + Move + "</Schema.Move>")]
        [TestCase("<Schema.Guard/>")]
        [TestCase("<Schema.Guard>" + Move + Move + "</Schema.Guard>")]
        [TestCase("<Schema.Select/>")]
        [TestCase("<Sequence/>")]
        [TestCase("<Inverter>" + Move + Move + "</Inverter>")]
        [TestCase("<If>" + Move + "</If>")]
        [TestCase("<If if='true' else='Running'>" + Move + "</If>")]
        [TestCase("<IfElse if='true'>" + Move + "</IfElse>")]
        [TestCase("<Switch2 variable='{v}' case_1='1'>" + Move + Move + "</Switch2>")]
        [TestCase("<SubTree/>")]
        [TestCase(Move + "<Variable name='a' type='int'/>")]
        [TestCase("<Variable name='a' type='long'/>" + Move)]
        public void RejectsMistakes(string body)
        {
            Assert.Throws<XmlSchemaValidationException>(() => Validate($"<Kodama><Tree id='Main'>{body}</Tree></Kodama>"));
        }
    }
}
