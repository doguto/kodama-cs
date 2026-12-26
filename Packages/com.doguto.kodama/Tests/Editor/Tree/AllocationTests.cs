using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Kodama.Tests
{
    // 組み込みのノードと式は、最初の tick から Halt まで GC のヒープを確保しない
    public class AllocationTests
    {
        static readonly PortSchema[] actionPorts = new PortSchema[0];

        // Running と Success を交互に返す
        sealed class Alternate : ActionNode
        {
            bool isSecond;

            protected override Status OnTick()
            {
                isSecond = !isSecond;
                return isSecond ? Status.Running : Status.Success;
            }
        }

        sealed class IsNear : ScriptFunction
        {
            internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("x"), PortSchema.In<float>("limit", 10) };

            In<int> x;
            In<float> limit;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
            {
                x = portBinder.In<int>(0);
                limit = portBinder.In<float>(1);
            }

            public override bool Evaluate() => x.Value < limit.Value;
        }

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("Allocation.Action", ComponentCategory.Action, actionPorts, () => new Alternate());
            ComponentRegistry.Add("AllocationIsNear", ComponentCategory.ScriptFunction, IsNear.KodamaPorts, () => new IsNear());
        }

        // <A/> は Running のあと Success、<S/> と <F/> はすぐ終わる
        static void AssertDoesNotAllocate(string body)
        {
            var xml = "<Kodama><Tree id='M'>"
                + body.Replace("<A/>", "<Allocation.Action/>").Replace("<S/>", "<AlwaysSuccess/>").Replace("<F/>", "<AlwaysFailure/>")
                + "</Tree></Kodama>";
            var template = Generator.Generate(new Analyzer(true).Analyze(new[] { XmlParser.Parse(xml, "t.xml") }, "M"));
            AssertDoesNotAllocate(() => template.Instantiate(new Blackboard(), new InjectTable()));
        }

        static void AssertDoesNotAllocate(Func<Tree> create)
        {
            // Mono はメソッドを最初に JIT するときに確保することがある. それを数えないよう、別の個体で先に 1 度動かす
            Run(create());

            var tree = create();
            Assert.That(() => Run(tree), Is.Not.AllocatingGCMemory());
        }

        static void Run(Tree tree)
        {
            for (var i = 0; i < 9; i++)
            {
                if (tree.Tick() != Status.Running) tree.Reset();
            }
            tree.Halt();
        }

        [TestCase("<AlwaysSuccess/>")]
        [TestCase("<AlwaysFailure/>")]
        [TestCase("<Sleep milliseconds='0'/>")]
        [TestCase("<Sleep milliseconds='60000'/>")]
        [TestCase("<Wait milliseconds='60000'/>")]
        [TestCase("<Sequence><A/><S/><A/></Sequence>")]
        [TestCase("<Sequence><A/><F/></Sequence>")]
        [TestCase("<SequenceWithMemory><A/><F/></SequenceWithMemory>")]
        [TestCase("<Fallback><F/><A/></Fallback>")]
        [TestCase("<Parallel><A/><Sequence><A/><A/></Sequence></Parallel>")]
        [TestCase("<Parallel success_count='1'><A/><Sleep milliseconds='60000'/></Parallel>")]
        [TestCase("<ParallelAll><A/><Sequence><A/><F/></Sequence></ParallelAll>")]
        [TestCase("<Inverter><A/></Inverter>")]
        [TestCase("<ForceSuccess><F/></ForceSuccess>")]
        [TestCase("<ForceFailure><A/></ForceFailure>")]
        [TestCase("<KeepRunningUntilFailure><A/></KeepRunningUntilFailure>")]
        [TestCase("<Repeat cycles='2'><A/></Repeat>")]
        [TestCase("<Retry attempts='2'><Inverter><A/></Inverter></Retry>")]
        [TestCase("<Timeout milliseconds='0'><A/></Timeout>")]
        [TestCase("<Timeout milliseconds='60000'><A/></Timeout>")]
        [TestCase("<Delay milliseconds='0'><A/></Delay>")]
        [TestCase("<Delay milliseconds='60000'><A/></Delay>")]
        [TestCase("<If if='true'><A/></If>")]
        [TestCase("<If if='false'><A/></If>")]
        [TestCase("<While if='true' loop_count='2'><A/></While>")]
        [TestCase("<Sequence><Script code='n := 0'/><While if='n &lt; 2'><Sequence><A/><Script code='n += 1'/></Sequence></While></Sequence>")]
        [TestCase("<IfElse if='false'><S/><A/></IfElse>")]
        [TestCase("<Variable name='mode' type='string' initial_value='attack'/><Switch2 variable='{mode}' case_1='idle' case_2='attack'><S/><A/><F/></Switch2>")]
        public void NodesDoNotAllocate(string body) => AssertDoesNotAllocate(body);

        // 最適化で作られるノード
        [Test]
        public void SyncNodesDoNotAllocate()
        {
            AssertDoesNotAllocate(() => new TestTree(new SyncSequenceNode { Children = new Node[] { new AlwaysSuccessNode(), new AlwaysFailureNode() } }).Build());
            AssertDoesNotAllocate(() => new TestTree(new SyncFallbackNode { Children = new Node[] { new AlwaysFailureNode(), new AlwaysSuccessNode() } }).Build());
        }

        enum Mode { Idle, Attack }

        [Test]
        public void WritesDoNotAllocate()
        {
            AssertWriteDoesNotAllocate(Mode.Idle, Mode.Attack);
            AssertWriteDoesNotAllocate(1, 2);
            AssertWriteDoesNotAllocate("a", "b");
            AssertWriteDoesNotAllocate(Vector3.zero, Vector3.one);
        }

        static void AssertWriteDoesNotAllocate<T>(T first, T second)
        {
            var slot = new Slot<T> { Blackboard = new Blackboard() };
            slot.Write(first);
            Assert.That(() =>
            {
                slot.Write(first);
                slot.Write(second);
            }, Is.Not.AllocatingGCMemory());
        }

        [TestCase("i := 7; i += 1; i -= 2; i *= 3; i /= 4; j := -i % 5 + 2 * i")]
        [TestCase("f := 1.5; f += 1; f -= 0.5; f *= 3; f /= 4; g := -f + i / 2.0; i := 3")]
        [TestCase("b := !(1 &lt; 2) || 2.5 &gt;= 1 &amp;&amp; true; c := b == false; d := b != c")]
        [TestCase("s := \"idle\"; t := s == \"idle\" ? \"attack\" : s; u := s != t")]
        [TestCase("i := b ? 1 : 2; f := b ? 1.5 : i; b := i &lt;= 2")]
        [TestCase("near := AllocationIsNear(x: a) &amp;&amp; !AllocationIsNear(x: 3, limit: 1.5); a += 1")]
        public void ScriptsDoNotAllocate(string code) => AssertDoesNotAllocate("<Script code='" + code + "'/>");
    }
}
