using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class WatchTests
    {
        sealed class Evaluations
        {
            public int Count;
        }

        // 評価の回数を数えるために、isPureFunction を偽って登録する
        sealed class IsPositive : ScriptFunction
        {
            internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("x") };

            In<int> x;
            Evaluations evaluations;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
            {
                x = portBinder.In<int>(0);
                evaluations = injectTable.Require<Evaluations>("WatchIsPositive", "evaluations");
            }

            public override bool Evaluate()
            {
                evaluations.Count++;
                return x.Value > 0;
            }
        }

        sealed class Stay : ActionNode
        {
            protected override Status OnTick() => Status.Running;
        }

        static readonly PortSchema[] stayPorts = new PortSchema[0];
        static readonly PortSchema[] unwatchedPorts = { PortSchema.In<int>("x") };

        Evaluations evaluations;
        Blackboard blackboard;

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("WatchStay", ComponentCategory.Action, stayPorts, () => new Stay());
            ComponentRegistry.Add("WatchIsPositive", ComponentCategory.ScriptFunction, IsPositive.KodamaPorts, () => new IsPositive(), true);
            ComponentRegistry.Add("WatchReadsOther", ComponentCategory.ScriptFunction, unwatchedPorts, () => new IsPositive());
        }

        [SetUp]
        public void SetUp()
        {
            evaluations = new Evaluations();
            blackboard = new Blackboard();
        }

        Tree Build(string body)
        {
            var xml = $"<Kodama><Tree id='M'><Variable name='x' type='int'/><Variable name='y' type='int'/>{body}</Tree></Kodama>";
            var tree = new Analyzer(true).Analyze(new[] { XmlParser.Parse(xml, "t.xml") }, "M");
            return Generator.Generate(tree).Instantiate(blackboard, new InjectTable().Add(evaluations));
        }

        int CountOnTick(Tree tree)
        {
            var before = evaluations.Count;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            return evaluations.Count - before;
        }

        [Test]
        public void EvaluatesOnlyWhenAWatchedValueChanges()
        {
            blackboard.Set("x", 1);
            var tree = Build("<While if='WatchIsPositive(x: x)'><WatchStay/></While>");
            tree.Tick();
            CountOnTick(tree);

            Assert.That(CountOnTick(tree), Is.Zero);

            blackboard.Set("x", 1);
            Assert.That(CountOnTick(tree), Is.Zero, "the same value");

            blackboard.Set("y", 5L);
            Assert.That(CountOnTick(tree), Is.Zero, "a key no condition reads");

            blackboard.Set("x", 2);
            Assert.That(CountOnTick(tree), Is.EqualTo(1));
            Assert.That(CountOnTick(tree), Is.Zero);

            blackboard.Set("x", 0);
            Assert.That(tree.Tick(), Is.Not.EqualTo(Status.Running));
        }

        enum Mode { Idle, Attack }

        struct Plain
        {
            public int X;
        }

        static readonly object[] valuePairs =
        {
            new object[] { Mode.Idle, Mode.Attack },
            new object[] { new Vector3(1, 2, 3), new Vector3(1, 2, 4) },
            new object[] { new Plain { X = 1 }, new Plain { X = 2 } },
            new object[] { "a", "b" },
            new object[] { 1.5f, 2.5f },
        };

        [TestCaseSource(nameof(valuePairs))]
        public void EveryTypeAdvancesOnlyWhenTheValueChanges<T>(T first, T second)
        {
            var slot = new Slot<T>(first) { Blackboard = blackboard };
            var version = blackboard.WatchedVersion;

            slot.Write(first);
            Assert.That(blackboard.WatchedVersion, Is.EqualTo(version));

            slot.Write(second);
            Assert.That(blackboard.WatchedVersion, Is.EqualTo(version + 1));
            Assert.That(slot.Value, Is.EqualTo(second));
        }

        // 値が既定値と同じでも、書いたものは残す
        [TestCase(true)]
        [TestCase(false)]
        public void InitialValueDoesNotOverwriteAWrittenDefault(bool isWrittenByScript)
        {
            const string variable = "<Variable name='n' type='int' initial_value='5'/>";
            if (isWrittenByScript) Build("<Script code='n := 0'/>").Tick();
            else blackboard.Set("n", 0L);

            Build(variable + "<AlwaysSuccess/>");

            Assert.That(blackboard.Get<long>("n"), Is.Zero);
        }

        [Test]
        public void FunctionThatReadsOtherStateIsEvaluatedEveryTick()
        {
            blackboard.Set("x", 1);
            var tree = Build("<While if='WatchReadsOther(x: x)'><WatchStay/></While>");
            tree.Tick();

            Assert.That(CountOnTick(tree), Is.EqualTo(1));
            Assert.That(CountOnTick(tree), Is.EqualTo(1));
        }

        // Timeout は毎 tick Check する. それにつられて条件まで評価しない
        [Test]
        public void UnwatchedNodeDoesNotEvaluateWatchedConditions()
        {
            blackboard.Set("x", 1);
            var tree = Build("<Timeout milliseconds='1000000'><While if='WatchIsPositive(x: x)'><WatchStay/></While></Timeout>");
            tree.Tick();
            CountOnTick(tree);

            Assert.That(CountOnTick(tree), Is.Zero);
            blackboard.Set("x", 0);
            Assert.That(tree.Tick(), Is.Not.EqualTo(Status.Running));
        }

        [Test]
        public void EachParallelChildNoticesTheChange()
        {
            blackboard.Set("x", 1L);
            const string child = "<While if='x &gt; 0'><WatchStay/></While>";
            var tree = Build($"<ParallelAll>{child}{child}</ParallelAll>");
            tree.Tick();
            tree.Tick();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));

            blackboard.Set("x", 0L);
            Assert.That(tree.Tick(), Is.Not.EqualTo(Status.Running));
        }

        [Test]
        public void TreesOnTheSameBlackboardNoticeTheChange()
        {
            blackboard.Set("x", 1);
            var first = Build("<While if='WatchIsPositive(x: x)'><WatchStay/></While>");
            var second = Build("<While if='WatchIsPositive(x: x)'><WatchStay/></While>");
            first.Tick();
            second.Tick();
            first.Tick();
            second.Tick();

            blackboard.Set("x", 0);
            Assert.That(first.Tick(), Is.Not.EqualTo(Status.Running));
            Assert.That(second.Tick(), Is.Not.EqualTo(Status.Running));
        }
    }
}
