using NUnit.Framework;

namespace Kodama.Tests
{
    public class ParallelTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        static TestTree Parallel(int successThreshold, int failureThreshold, params TestTree[] children) =>
            new TestTree((nodes, maxDepth, indices) => new ParallelNode(successThreshold, failureThreshold, nodes, maxDepth, new Context(new Blackboard(), false), indices), children);

        static TestTree ChainedParallelAll(params TestTree[] children) =>
            new TestTree((nodes, maxDepth, indices) => new ParallelAllNode(1, nodes, maxDepth, new Context(new Blackboard(), false, true), indices), children);

        static TestTree ParallelAll(int failureThreshold, params TestTree[] children) =>
            new TestTree((nodes, maxDepth, indices) => new ParallelAllNode(failureThreshold, nodes, maxDepth, new Context(new Blackboard(), false), indices), children);

        static ScriptedAction Returns(Status status) => new ScriptedAction { Behavior = () => status };

        [Test]
        public void ChainActionsAppliesInsideAndAfterParallel()
        {
            var inside = new[] { new ScriptedAction(), new ScriptedAction() };
            var after = new ScriptedAction();
            var tree = T(new TestSequence(), ChainedParallelAll(T(new TestSequence(), T(inside[0]), T(inside[1]))), T(after)).Build(true);

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(inside[1].Ticks, Is.EqualTo(1));
            Assert.That(after.Ticks, Is.EqualTo(1));
        }

        [Test]
        public void ParallelSucceedsWhenTheSuccessThresholdIsReached()
        {
            var first = new ScriptedAction();
            var count = 0;
            var second = new ScriptedAction { Behavior = () => ++count < 3 ? Status.Running : Status.Success };
            var tree = Parallel(2, 1, T(first), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(first.Ticks, Is.EqualTo(1));
        }

        // 成功 2 には届かなくなった時点で失敗
        [Test]
        public void ParallelFailsWhenTheFailureThresholdIsReached()
        {
            var count = 0;
            var first = new ScriptedAction { Behavior = () => ++count < 2 ? Status.Running : Status.Failure };
            var second = new ScriptedAction();
            var tree = Parallel(2, 1, T(first), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(second.Ticks, Is.EqualTo(1));
        }

        [Test]
        public void ParallelDoesNotTickTheRestOnceDecided()
        {
            var second = new ScriptedAction();
            var third = new ScriptedAction();
            var tree = Parallel(3, 1, T(Returns(Status.Failure)), T(second), T(third)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(second.Ticks, Is.EqualTo(0));
            Assert.That(third.Ticks, Is.EqualTo(0));
        }

        [Test]
        public void ParallelHaltsTheRunningChildrenWhenDecided()
        {
            var running = Returns(Status.Running);
            var tree = Parallel(1, 2, T(running), T(new ScriptedAction())).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(running.Halts, Is.EqualTo(1));
        }

        // 子の strand は前の Action が使った枠を引き継ぐので、その次の tick に始まる
        [Test]
        public void EachChildAdvancesOneActionPerTick()
        {
            var s = new ScriptedAction[6];
            for (var index = 0; index < s.Length; index++)
            {
                s[index] = new ScriptedAction();
            }

            var tree = T(new SequenceNode(),
                T(s[0]),
                Parallel(2, 1,
                    T(new SequenceNode(), T(s[1]), T(s[2])),
                    T(new SequenceNode(), T(s[3]), T(s[4]), T(s[5])))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That((s[0].Ticks, s[1].Ticks, s[3].Ticks), Is.EqualTo((1, 0, 0)));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That((s[1].Ticks, s[2].Ticks, s[3].Ticks, s[4].Ticks), Is.EqualTo((1, 0, 1, 0)));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That((s[2].Ticks, s[4].Ticks, s[5].Ticks), Is.EqualTo((1, 1, 0)));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That((s[2].Ticks, s[5].Ticks), Is.EqualTo((1, 1)));
        }

        // 子の strand も自分の Check を毎 tick 呼ぶ
        [Test]
        public void ChildStrandsCheckTheirOwnNodes()
        {
            var stop = new StopWhen();
            var tree = Parallel(2, 1, T(stop, T(Returns(Status.Running))), T(Returns(Status.Running))).Build();

            tree.Tick();
            tree.Tick();
            Assert.That(stop.Checks, Is.EqualTo(1));

            stop.Stop = true;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void ParallelHaltsEveryChildWhenHaltedAndStartsOverOnReentry()
        {
            var stop = new StopWhen();
            var first = new ScriptedAction();
            var count = 0;
            var second = new ScriptedAction { Behavior = () => ++count < 100 ? Status.Running : Status.Success };
            var third = Returns(Status.Running);
            var tree = T(stop,
                Parallel(2, 1,
                    T(new SequenceNode(), T(first), T(second)),
                    T(third))).Build();

            for (var tick = 0; tick < 5; tick++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            }

            Assert.That((first.Ticks, second.Ticks, third.Ticks), Is.EqualTo((1, 4, 5)));

            stop.Stop = true;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That((second.Halts, third.Halts), Is.EqualTo((1, 1)));

            stop.Stop = false;
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void ParallelAllWaitsForEveryChild()
        {
            var first = Returns(Status.Failure);
            var second = Returns(Status.Running);
            var third = Returns(Status.Success);
            var tree = ParallelAll(2, T(first), T(second), T(third)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));

            second.Behavior = () => Status.Success;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That((first.Ticks, third.Ticks), Is.EqualTo((1, 1)));

            second.Behavior = () => Status.Failure;
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void ParallelAllDoesNotStopAtTheFirstFailure()
        {
            var second = Returns(Status.Running);
            var tree = ParallelAll(1, T(Returns(Status.Failure)), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));

            second.Behavior = () => Status.Success;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }
    }
}
