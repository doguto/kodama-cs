using System.Linq;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class GraphPortsTests
    {
        static XmlTextElement Parse(string tree) => XmlTextDocument.Parse($"<Kodama><Tree id='Main'>{tree}</Tree></Kodama>", "t.xml").Root.Children[0];

        static GraphPort[] Get(string node) => GraphPorts.Get(Parse(node).Children[0]).ToArray();

        [Test]
        public void DefaultValuesAreShownAsWrittenInTheDefinition()
        {
            var schemas = new[] { PortSchema.In("speed", 3.5f), PortSchema.In("loop", true), PortSchema.In<int>("count") };
            ComponentRegistry.Add("GraphPortsDefault", ComponentCategory.Action, schemas, () => new AlwaysSuccessNode());

            var ports = Get("<GraphPortsDefault/>");

            Assert.That(System.Array.ConvertAll(ports, port => port.Default), Is.EqualTo(new[] { "3.5", "true", "" }));
        }

        [Test]
        public void ListsOmittedAttributesWithDefaults()
        {
            var ports = Get("<While if='x'><AlwaysSuccess/></While>");

            Assert.That(ports.Select(port => port.Name), Is.EqualTo(new[] { "if", "else", "loop_count" }));
            Assert.That(ports.Select(port => port.Default), Is.EqualTo(new[] { "", "Failure", "-1" }));
            Assert.That(ports.Select(port => port.IsRequired), Is.EqualTo(new[] { true, false, false }));
        }

        [Test]
        public void KeepsAlternativeAndUnknownNames()
        {
            Assert.That(Get("<Retry num_attempts='3'><AlwaysSuccess/></Retry>").Select(port => port.Name), Is.EqualTo(new[] { "num_attempts" }));
            Assert.That(Get("<Sequence typo='3'><AlwaysSuccess/></Sequence>").Select(port => port.Name), Is.EqualTo(new[] { "typo" }));
        }

        [Test]
        public void HidesAttributesShownElsewhere()
        {
            Assert.That(Get("<Switch2 variable='{x}' case_1='a' case_2='b'/>").Select(port => port.Name), Is.EqualTo(new[] { "variable" }));
            Assert.That(Get("<SubTree id='A' target='{x}'/>").Select(port => port.Name), Is.EqualTo(new[] { "target" }));
        }

        [TestCase("<Sleep/>", "10", true)]
        [TestCase("<Sleep/>", "{time}", true)]
        [TestCase("<Sleep/>", "ten", false)]
        [TestCase("<Sleep/>", "", false)]
        [TestCase("<If/>", "x > 1", true)]
        [TestCase("<If/>", "x >", false)]
        [TestCase("<If/>", "", false)]
        [TestCase("<Script/>", "x = 1; y += 2", true)]
        [TestCase("<Script/>", "x", false)]
        [TestCase("<Script/>", "", false)]
        public void FindsInvalidValues(string node, string text, bool isValid)
        {
            Assert.That(Get(node)[0].GetError(text) == null, Is.EqualTo(isValid));
        }

        [TestCase("<Sequence/>", false)]
        [TestCase("<Sequence><A/></Sequence>", true)]
        [TestCase("<Inverter/>", false)]
        [TestCase("<Inverter><A/></Inverter>", true)]
        [TestCase("<Inverter><A/><A/></Inverter>", false)]
        [TestCase("<IfElse if='x'><A/></IfElse>", false)]
        [TestCase("<Switch1 variable='{x}' case_1='a'><A/></Switch1>", false)]
        [TestCase("<Switch1 variable='{x}' case_1='a'><A/><A/></Switch1>", true)]
        [TestCase("<Sleep><A/></Sleep>", false)]
        [TestCase("<Sleep/>", true)]
        [TestCase("<NotRegistered/>", false)]
        public void FindsErrorsOfANode(string node, bool isValid)
        {
            Assert.That(GraphNodeErrors.Get(Parse(node).Children[0]) == null, Is.EqualTo(isValid));
        }

        [Test]
        public void CollectsKeysOfTheTree()
        {
            var keys = TreeKeys.Collect(Parse("<Variable name='v' type='int'/><Sequence><Sleep milliseconds='{time}'/><SubTree id='S' a='{@root}'/>"
                + "<If if='IsNear(target: player) &amp;&amp; hp > 1'><Script code='count += step'/></If><If if='broken >'><AlwaysSuccess/></If></Sequence>"));

            Assert.That(keys, Is.EqualTo(new[] { "count", "hp", "player", "step", "time", "v" }));
        }
    }
}
