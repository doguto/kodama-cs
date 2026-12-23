using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class GeneratorTests
    {
        static readonly PortSchema[] successPorts = new PortSchema[0];
        static readonly PortSchema[] failurePorts = new PortSchema[0];
        static readonly PortSchema[] actionPorts = new PortSchema[0];
        static readonly PortSchema[] inverterPorts = new PortSchema[0];
        static readonly PortSchema[] fallbackPorts = new PortSchema[0];

        // Instantiate で作られた順
        static readonly List<ScriptedAction> actions = new List<ScriptedAction>();

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("Generator.Success", ComponentCategory.SyncAction, successPorts, () => new Quick());
            ComponentRegistry.Add("Generator.Failure", ComponentCategory.SyncAction, failurePorts, () => new Fail());
            ComponentRegistry.Add("Generator.Inverter", ComponentCategory.Decorator, inverterPorts, () => new TestInverter());
            ComponentRegistry.Add("Generator.Fallback", ComponentCategory.Control, fallbackPorts, () => new TestFallback());
            ComponentRegistry.Add("Generator.Action", ComponentCategory.Action, actionPorts, () =>
            {
                var action = new ScriptedAction { Behavior = () => Status.Running };
                actions.Add(action);
                return action;
            });
        }

        [SetUp]
        public void ClearActions() => actions.Clear();

        static TreeTemplate Generate(string trees) =>
            Generator.Generate(new Analyzer(true).Analyze(new[] { XmlParser.Parse("<Kodama>" + trees + "</Kodama>", "t.xml") }, "M"));

        static TreeTemplate GenerateBody(string body) =>
            Generate("<Tree id='M'>" + body.Replace("<S/>", "<Generator.Success/>").Replace("<F/>", "<Generator.Failure/>").Replace("<A/>", "<Generator.Action/>") + "</Tree>");

        [TestCase("<S/>", Status.Success)]
        [TestCase("<Sequence><S/><F/></Sequence>", Status.Failure)]
        [TestCase("<Sequence><S/><S/></Sequence>", Status.Success)]
        [TestCase("<SequenceWithMemory><S/><F/></SequenceWithMemory>", Status.Failure)]
        [TestCase("<Fallback><F/><S/></Fallback>", Status.Success)]
        [TestCase("<Parallel success_count='1'><A/><S/></Parallel>", Status.Success)]
        [TestCase("<Parallel success_count='1' failure_count='2'><F/><A/></Parallel>", Status.Running)]
        [TestCase("<ParallelAll><S/><F/></ParallelAll>", Status.Failure)]
        [TestCase("<ParallelAll max_failures='2'><S/><F/></ParallelAll>", Status.Success)]
        [TestCase("<Inverter><S/></Inverter>", Status.Failure)]
        [TestCase("<ForceSuccess><F/></ForceSuccess>", Status.Success)]
        [TestCase("<ForceFailure><S/></ForceFailure>", Status.Failure)]
        [TestCase("<KeepRunningUntilFailure><S/></KeepRunningUntilFailure>", Status.Running)]
        [TestCase("<Repeat cycles='2'><S/></Repeat>", Status.Success)]
        [TestCase("<Retry attempts='2'><F/></Retry>", Status.Failure)]
        [TestCase("<Timeout milliseconds='0'><S/></Timeout>", Status.Failure)]
        [TestCase("<Timeout milliseconds='60000'><S/></Timeout>", Status.Success)]
        [TestCase("<Delay milliseconds='60000'><S/></Delay>", Status.Running)]
        [TestCase("<Generator.Inverter><S/></Generator.Inverter>", Status.Failure)]
        [TestCase("<Generator.Fallback><F/><S/></Generator.Fallback>", Status.Success)]
        public void GeneratesEveryKindOfNode(string body, Status expected)
        {
            Assert.That(GenerateBody(body).Instantiate().Tick(), Is.EqualTo(expected));
        }

        // 子の番号は、間に孫が入っても正しい. ノードは前順に作る
        [Test]
        public void ConnectsNestedChildren()
        {
            var tree = GenerateBody("<Sequence><Repeat cycles='1'><Inverter><A/></Inverter></Repeat><Fallback><F/><A/></Fallback><A/></Sequence>").Instantiate();

            Assert.That(actions.Count, Is.EqualTo(3));
            tree.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 0, 0 }));

            actions[0].Behavior = () => Status.Failure;
            tree.Tick();
            tree.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 2, 1, 0 }));

            actions[1].Behavior = () => Status.Success;
            actions[2].Behavior = () => Status.Success;
            tree.Tick();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 2, 2, 1 }));
        }

        [Test]
        public void GeneratesSubTreesInPlace()
        {
            var tree = Generate("<Tree id='M'><Sequence><SubTree id='P'/><SubTree id='P'/></Sequence></Tree><Tree id='P'><Inverter><Generator.Failure/></Inverter></Tree>").Instantiate();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        // 同じ Template から作った個体は、ノードも進み具合も共有しない. Parallel が持つ strand も個体ごと
        [Test]
        public void InstancesAreIndependent()
        {
            var template = GenerateBody("<Parallel><A/><Sequence><S/><A/></Sequence></Parallel>");
            var first = template.Instantiate();
            var second = template.Instantiate();

            Assert.That(actions.Count, Is.EqualTo(4));
            first.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 1, 0, 0 }));

            second.Tick();
            first.Halt();
            Assert.That(actions.Select(action => action.Halts), Is.EqualTo(new[] { 1, 1, 0, 0 }));
            Assert.That(first.IsRunning, Is.False);
            Assert.That(second.Tick(), Is.EqualTo(Status.Running));
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 1, 2, 2 }));
        }
    }
}
