using System;
using System.Collections.Generic;
using NUnit.Framework;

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
            protected override Status Tick() => Status.Running;
        }

        sealed class PassThrough : DecoratorNode
        {
            protected override NodeResult Tick() => EnterChild();
        }

        sealed class Second : ControlNode
        {
            public int Count => ChildCount;

            protected override NodeResult Tick() => EnterChild(1);
        }

        [Test]
        public void ActionStartsOnceWhileRunning()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Success);

            action.TickCore();
            action.TickCore();
            var result = action.TickCore();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "tick", "tick" }));
            Assert.That(result.Status, Is.EqualTo(Status.Success));
        }

        [Test]
        public void ActionStartsAgainAfterFinishing()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Success);
            action.Results.Enqueue(Status.Failure);

            action.TickCore();
            action.TickCore();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "start", "tick" }));
        }

        [Test]
        public void RunningActionStaysWithoutAChild()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);

            var result = action.TickCore();

            Assert.That(result.Status, Is.EqualTo(Status.Running));
            Assert.That(result.NextChild, Is.EqualTo(NodeResult.NoChild));
        }

        [Test]
        public void ActionIsHaltedOnlyWhileRunning()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Success);
            action.Results.Enqueue(Status.Running);

            action.TickCore();
            action.HaltCore();
            action.TickCore();
            action.HaltCore();

            Assert.That(action.Calls, Is.EqualTo(new[] { "start", "tick", "start", "tick", "halt" }));
        }

        [Test]
        public void HaltedActionStartsAgain()
        {
            var action = new RecordingAction();
            action.Results.Enqueue(Status.Running);
            action.Results.Enqueue(Status.Running);

            action.TickCore();
            action.HaltCore();
            action.TickCore();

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
            Assert.Throws<InvalidOperationException>(() => new RunningSync().TickCore());
        }

        [Test]
        public void DecoratorEntersItsChild()
        {
            var decorator = new PassThrough { Child = 4 };

            Assert.That(decorator.TickCore().NextChild, Is.EqualTo(4));
        }

        // Next を書かなければ子の結果で終わる
        [Test]
        public void DecoratorFinishesWithTheChildStatusByDefault()
        {
            var result = new PassThrough { Child = 4 }.NextCore(Status.Failure);

            Assert.That(result.Status, Is.EqualTo(Status.Failure));
            Assert.That(result.NextChild, Is.EqualTo(NodeResult.NoChild));
        }

        [Test]
        public void ControlEntersTheChildAtThePosition()
        {
            var control = new Second { Children = new[] { 3, 7, 9 } };

            Assert.That(control.Count, Is.EqualTo(3));
            Assert.That(control.TickCore().NextChild, Is.EqualTo(7));
        }
    }
}
