using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class ControlTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        static ScriptedAction Returns(Status status) => new ScriptedAction { Behavior = () => status };

        [Test]
        public void SequenceSucceedsWhenEveryChildSucceeds()
        {
            var tree = T(new SequenceNode(), T(new Quick()), T(new Quick())).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [Test]
        public void SequenceStopsAtTheFirstFailure()
        {
            var last = new Quick();
            var tree = T(new SequenceNode(), T(new Quick()), T(Returns(Status.Failure)), T(last)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(last.Ticks, Is.EqualTo(0));
        }

        [Test]
        public void SequenceStartsOverAfterFailing()
        {
            var first = new Quick();
            var count = 0;
            var second = new ScriptedAction { Behavior = () => ++count < 2 ? Status.Failure : Status.Success };
            var tree = T(new SequenceNode(), T(first), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void SequenceStartsOverAfterHalt()
        {
            var first = new Quick();
            var tree = T(new SequenceNode(), T(first), T(Returns(Status.Running))).Build();

            tree.Tick();
            tree.Reset();
            tree.Tick();

            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        // 失敗した子から入り直す
        [Test]
        public void SequenceWithMemoryResumesFromTheFailedChild()
        {
            var first = new ScriptedAction();
            var count = 0;
            var second = new ScriptedAction { Behavior = () => ++count < 2 ? Status.Failure : Status.Success };
            var tree = T(new SequenceWithMemoryNode(), T(first), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(first.Ticks, Is.EqualTo(1));
        }

        [Test]
        public void SequenceWithMemoryStartsOverAfterSucceeding()
        {
            var first = new Quick();
            var tree = T(new SequenceWithMemoryNode(), T(first), T(new Quick())).Build();

            tree.Tick();
            tree.Reset();
            tree.Tick();

            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void SequenceWithMemoryStartsOverAfterHalt()
        {
            var first = new Quick();
            var tree = T(new SequenceWithMemoryNode(), T(first), T(Returns(Status.Running))).Build();

            tree.Tick();
            tree.Reset();
            tree.Tick();

            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        // すぐ終わる子の Failure では止まらず、同じ tick に次の子へ進む
        [Test]
        public void FallbackStopsAtTheFirstSuccess()
        {
            var action = new ScriptedAction();
            var tree = T(new FallbackNode(), T(new Fail()), T(new Fail()), T(new Quick()), T(action)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(action.Ticks, Is.EqualTo(0));
        }

        [Test]
        public void FallbackFailsWhenEveryChildFails()
        {
            var tree = T(new FallbackNode(), T(new Fail()), T(new Fail())).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void FallbackStartsOverAfterSucceeding()
        {
            var first = new Fail();
            var tree = T(new FallbackNode(), T(first), T(new Quick())).Build();

            tree.Tick();
            tree.Reset();
            tree.Tick();

            Assert.That(first.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void EmptyControls()
        {
            Assert.That(T(new SequenceNode()).Build().Tick(), Is.EqualTo(Status.Success));
            Assert.That(T(new SequenceWithMemoryNode()).Build().Tick(), Is.EqualTo(Status.Success));
            Assert.That(T(new FallbackNode()).Build().Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void SyncSequenceTicksTheChildrenInPlace()
        {
            var log = new List<string>();
            var children = new Node[] { new Mark("1", log), new Mark("2", log), new Fail(), new Mark("3", log) };
            var tree = T(new SyncSequenceNode { Children = children }).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(log, Is.EqualTo(new[] { "t1", "t2" }));
        }

        [Test]
        public void SyncFallbackStopsAtTheFirstSuccess()
        {
            var log = new List<string>();
            var children = new Node[] { new Fail(), new Mark("1", log), new Mark("2", log) };
            var tree = T(new SyncFallbackNode { Children = children }).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(log, Is.EqualTo(new[] { "t1" }));
        }

        [Test]
        public void SyncFallbackFailsWhenEveryChildFails()
        {
            var tree = T(new SyncFallbackNode { Children = new Node[] { new Fail(), new Fail() } }).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        // まとめないときと同じく、次の tick は投げた子から再開する
        [Test]
        public void SyncSequenceResumesFromTheThrowingChild()
        {
            var log = new List<string>();
            var children = new Node[] { new Mark("1", log), new Mark("2", log) { Throws = true }, new Mark("3", log) };
            var tree = T(new SyncSequenceNode { Children = children }).Build();

            Assert.Throws<InvalidOperationException>(() => tree.Tick());
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(log, Is.EqualTo(new[] { "t1", "t2", "t2", "t3" }));
        }

        // まとめないときと同じく、外されたら投げた子を Halt する
        [Test]
        public void SyncSequenceHaltsTheThrowingChild()
        {
            var log = new List<string>();
            var children = new Node[] { new Mark("1", log), new Mark("2", log) { Throws = true }, new Mark("3", log) };
            var tree = T(new SyncSequenceNode { Children = children }).Build();

            Assert.Throws<InvalidOperationException>(() => tree.Tick());
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(log, Is.EqualTo(new[] { "t1", "t2", "h2", "t1", "t2", "t3" }));
        }
    }
}
