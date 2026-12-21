using NUnit.Framework;

namespace Kodama.Tests
{
    public class DecoratorTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        static ScriptedAction Returns(Status status) => new ScriptedAction { Behavior = () => status };

        [TestCase(Status.Success, Status.Failure)]
        [TestCase(Status.Failure, Status.Success)]
        [TestCase(Status.Running, Status.Running)]
        public void InverterFlipsTheResult(Status child, Status expected)
        {
            var tree = T(new InverterNode(), T(Returns(child))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(expected));
        }

        [TestCase(Status.Success)]
        [TestCase(Status.Failure)]
        public void ForceSuccessAlwaysSucceeds(Status child)
        {
            var tree = T(new ForceSuccessNode(), T(Returns(child))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [TestCase(Status.Success)]
        [TestCase(Status.Failure)]
        public void ForceFailureAlwaysFails(Status child)
        {
            var tree = T(new ForceFailureNode(), T(Returns(child))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void ForceSuccessWaitsForTheRunningChild()
        {
            var tree = T(new ForceSuccessNode(), T(Returns(Status.Running))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
        }

        // 入り直した Action は次の tick に始まる
        [Test]
        public void RepeatEntersTheChildAgainUpToTheLimit()
        {
            var child = new ScriptedAction();
            var tree = T(new RepeatNode(5), T(child)).Build();

            for (var tick = 1; tick <= 4; tick++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                Assert.That((child.Starts, child.Ticks), Is.EqualTo((tick, tick)));
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(child.Ticks, Is.EqualTo(5));
        }

        [Test]
        public void RepeatStopsAtTheFirstFailure()
        {
            var count = 0;
            var child = new ScriptedAction { Behavior = () => ++count < 2 ? Status.Success : Status.Failure };
            var tree = T(new RepeatNode(5), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void RepeatWithANegativeLimitNeverEnds()
        {
            var tree = T(new RepeatNode(-1), T(new ScriptedAction())).Build();

            for (var tick = 0; tick < 100; tick++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            }
        }

        // SyncAction は Action の枠を使わないので、1 tick で回りきる
        [Test]
        public void RepeatRunsASyncActionWithinOneTick()
        {
            var child = new Quick();
            var tree = T(new RepeatNode(3), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(child.Ticks, Is.EqualTo(3));
        }

        [Test]
        public void RepeatCountsFromZeroOnReentry()
        {
            var child = new Quick();
            var tree = T(new RepeatNode(2), T(child)).Build();

            tree.Tick();
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(child.Ticks, Is.EqualTo(4));
        }

        [Test]
        public void RetryEntersTheChildAgainUpToTheLimit()
        {
            var child = Returns(Status.Failure);
            var tree = T(new RetryNode(3), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Ticks, Is.EqualTo(3));
        }

        [Test]
        public void RetryStopsAtTheFirstSuccess()
        {
            var count = 0;
            var child = new ScriptedAction { Behavior = () => ++count < 2 ? Status.Failure : Status.Success };
            var tree = T(new RetryNode(5), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [Test]
        public void RetryWithANegativeLimitNeverEnds()
        {
            var tree = T(new RetryNode(-1), T(Returns(Status.Failure))).Build();

            for (var tick = 0; tick < 100; tick++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            }
        }

        // 子が Success なら次の tick に入り直す
        [Test]
        public void KeepRunningUntilFailureEntersTheChildAgainNextTick()
        {
            var count = 0;
            var child = new ScriptedAction { Behavior = () => ++count < 3 ? Status.Success : Status.Failure };
            var tree = T(new KeepRunningUntilFailureNode(), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Ticks, Is.EqualTo(3));
        }

        [Test]
        public void KeepRunningUntilFailureEntersASyncActionOncePerTick()
        {
            var child = new Quick();
            var tree = T(new KeepRunningUntilFailureNode(), T(child)).Build();

            tree.Tick();
            tree.Tick();

            Assert.That(child.Ticks, Is.EqualTo(2));
        }

        // SyncAction なので、前の Action と同じ tick に進む
        [Test]
        public void AlwaysSuccessDoesNotUseTheActionSlot()
        {
            var last = new ScriptedAction();
            var tree = T(new SequenceNode(), T(new ScriptedAction()), T(new AlwaysSuccessNode()), T(last)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(last.Ticks, Is.EqualTo(0));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [Test]
        public void AlwaysFailureDoesNotUseTheActionSlot()
        {
            var tree = T(new SequenceNode(), T(new ScriptedAction()), T(new AlwaysFailureNode())).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }
    }
}
