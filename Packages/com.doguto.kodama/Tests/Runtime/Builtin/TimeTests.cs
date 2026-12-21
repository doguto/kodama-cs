using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kodama.Tests
{
    // 1 フレームで時刻がちょうど 1/64 秒進む. 50 ms はフレーム 3（46.9 ms）では過ぎず、フレーム 4（62.5 ms）で過ぎる
    public class TimeTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        static SleepNode Sleep(int milliseconds)
        {
            var sleep = new SleepNode();
            sleep.Bind(new Slot[] { new Slot<int> { Value = milliseconds } }, null);
            return sleep;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 64;
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0;

        [UnityTest]
        public IEnumerator DelayEntersTheChildOnceTheDurationHasPassed()
        {
            var child = new ScriptedAction();
            var tree = T(new DelayNode(50), T(child)).Build();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(child.Ticks, Is.EqualTo(0));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(child.Ticks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DelayWaitsAgainAfterHalt()
        {
            var tree = T(new DelayNode(50), T(new ScriptedAction())).Build();

            tree.Tick();
            yield return null;
            yield return null;
            tree.Reset();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [UnityTest]
        public IEnumerator TimeoutHaltsTheChildAndFailsAfterTheDuration()
        {
            var child = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new TimeoutNode(50), T(child)).Build();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That((child.Ticks, child.Halts), Is.EqualTo((4, 1)));
        }

        [UnityTest]
        public IEnumerator TimeoutPassesTheResultThroughBeforeTheDuration()
        {
            var count = 0;
            var child = new ScriptedAction { Behavior = () => ++count < 3 ? Status.Running : Status.Failure };
            var tree = T(new TimeoutNode(50), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            yield return null;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            yield return null;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Halts, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator TimeoutMeasuresFromEachEntry()
        {
            var child = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new TimeoutNode(50), T(child)).Build();

            tree.Tick();
            yield return null;
            yield return null;
            tree.Reset();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void TimeoutOfZeroFailsWithoutEnteringTheChild()
        {
            var child = new ScriptedAction();
            var tree = T(new TimeoutNode(0), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Ticks, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator SleepSucceedsOnceTheDurationHasPassed()
        {
            var tree = T(Sleep(50)).Build();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [UnityTest]
        public IEnumerator SleepWaitsAgainAfterHalt()
        {
            var tree = T(Sleep(50)).Build();

            tree.Tick();
            yield return null;
            yield return null;
            tree.Reset();

            for (var frame = 0; frame < 4; frame++)
            {
                Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
                yield return null;
            }

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }
    }
}
