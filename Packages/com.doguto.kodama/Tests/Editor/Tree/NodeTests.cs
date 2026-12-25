using System.Collections.Generic;
using NUnit.Framework;
using AssertionException = UnityEngine.Assertions.AssertionException;

namespace Kodama.Tests
{
    public class NodeTests
    {
        // 呼ばれたフックを記録し、OnTick は Results の順に返す
        sealed class RecordingAction : ActionNode
        {
            public readonly List<string> Calls = new List<string>();
            public readonly Queue<Status> Results = new Queue<Status>();

            protected override void OnStart() => Calls.Add("start");

            protected override Status OnTick()
            {
                Calls.Add("tick");
                return Results.Dequeue();
            }

            protected override void OnHalt() => Calls.Add("halt");
        }

        sealed class RunningSync : SyncActionNode
        {
            public override NodeResult Tick() => NodeResult.Running;
        }

        sealed class PassThrough : DecoratorNode
        {
            public override NodeResult Tick() => EnterChild();
        }

        sealed class Second : ControlNode
        {
            public int Count => ChildCount;

            public override NodeResult Tick() => EnterChild(1);
        }

        [Test]
        public void ActionStartsOnceWhileRunning()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Success);

            action.Tick();
            action.Tick();
            var result = action.Tick();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "tick", "tick" }));
            Assert.That(result, Is.EqualTo(NodeResult.Success));
        }

        [Test]
        public void ActionStartsAgainAfterFinishing()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Success);
            action.Results.Enqueue(Status.Failure);

            action.Tick();
            action.Tick();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "start", "tick" }));
        }

        [Test]
        public void RunningActionStaysWithoutAChild()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);

            var result = action.Tick();

            Assert.That(result, Is.EqualTo(NodeResult.Running));
        }

        [Test]
        public void ActionIsHaltedOnlyWhileRunning()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Success);
            action.Results.Enqueue(Status.Running);

            action.Tick();
            action.Halt();
            action.Tick();
            action.Halt();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "start", "tick", "halt" }));
        }

        [Test]
        public void HaltedActionStartsAgain()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Running);

            action.Tick();
            action.Halt();
            action.Tick();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "halt", "start", "tick" }));
        }

        [Test]
        public void OnlyActionUsesTheActionSlot()
        {
            Assert.That(new RecordingAction().UsesActionSlot, Is.True);
            Assert.That(new RunningSync().UsesActionSlot, Is.False);
            Assert.That(new PassThrough().UsesActionSlot, Is.False);
            Assert.That(new Second().UsesActionSlot, Is.False);
        }

        [Test]
        public void SyncActionCannotReturnRunning()
        {
            var single = new Tree(new Node[] { new RunningSync() }, 1, new Context(false), new WatchedVersion());
            Assert.Throws<AssertionException>(() => single.Tick());

            var grouped = new SyncSequenceNode { Children = new Node[] { new RunningSync() } };
            Assert.Throws<AssertionException>(() => grouped.Tick());
        }

        [Test]
        public void DecoratorEntersItsChild()
        {
            var decorator = new PassThrough { Child = 4 };

            Assert.That(~(int)decorator.Tick(), Is.EqualTo(4));
        }

        [Test]
        public void DecoratorFinishesWithTheChildStatusByDefault()
        {
            var result = new PassThrough { Child = 4 }.Next(Status.Failure);

            Assert.That(result, Is.EqualTo(NodeResult.Failure));
        }

        [Test]
        public void ControlEntersTheChildAtThePosition()
        {
            var control = new Second { Children = new[] { 3, 7, 9 } };

            Assert.That(control.Count, Is.EqualTo(3));
            Assert.That(~(int)control.Tick(), Is.EqualTo(7));
        }
    }
}
