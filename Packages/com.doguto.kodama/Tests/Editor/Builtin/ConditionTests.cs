using NUnit.Framework;

namespace Kodama.Tests
{
    public class ConditionTests
    {
        sealed class Flag : ScriptEvaluator<bool>
        {
            public bool Value = true;
            public int Evaluations;

            public override bool Evaluate()
            {
                Evaluations++;
                return Value;
            }
        }

        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        [TestCase(Status.Success)]
        [TestCase(Status.Failure)]
        public void IfReturnsOtherwiseWithoutEnteringTheChild(Status otherwise)
        {
            var child = new ScriptedAction();
            var tree = T(new IfNode(new Flag { Value = false }, otherwise), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(otherwise));
            Assert.That(child.Starts, Is.EqualTo(0));
        }

        [Test]
        public void IfReturnsTheResultOfTheChild()
        {
            var child = new ScriptedAction { Behavior = () => Status.Failure };
            var tree = T(new IfNode(new Flag(), Status.Success), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void IfEvaluatesOnlyWhenItEnters()
        {
            var condition = new Flag();
            var child = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new IfNode(condition, Status.Success), T(child)).Build();

            tree.Tick();
            condition.Value = false;

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(child.Ticks, Is.EqualTo(2));
            Assert.That(condition.Evaluations, Is.EqualTo(1));
        }

        [TestCase(Status.Success)]
        [TestCase(Status.Failure)]
        public void WhileReturnsOtherwiseWithoutEnteringTheChild(Status otherwise)
        {
            var child = new ScriptedAction();
            var tree = T(new WhileNode(new Flag { Value = false }, otherwise, -1), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(otherwise));
            Assert.That(child.Starts, Is.EqualTo(0));
        }

        // 偽になった tick には、子を Tick しない
        [TestCase(Status.Success)]
        [TestCase(Status.Failure)]
        public void WhileStopsTheRunningChildWhenTheConditionTurnsFalse(Status otherwise)
        {
            var condition = new Flag();
            var child = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new WhileNode(condition, otherwise, 1), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(condition.Evaluations, Is.EqualTo(1));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(condition.Evaluations, Is.EqualTo(2));

            condition.Value = false;
            Assert.That(tree.Tick(), Is.EqualTo(otherwise));
            Assert.That(child.Ticks, Is.EqualTo(2));
            Assert.That(child.Halts, Is.EqualTo(1));
        }

        [Test]
        public void WhileEntersTheChildAgainUpToTheLoopCount()
        {
            var child = new ScriptedAction();
            var tree = T(new WhileNode(new Flag(), Status.Failure, 3), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(child.Starts, Is.EqualTo(3));

            // 入り直すと最初から数える
            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        [Test]
        public void WhileFailsWhenTheChildFails()
        {
            var child = new ScriptedAction { Behavior = () => Status.Failure };
            var tree = T(new WhileNode(new Flag(), Status.Success, -1), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
        }

        // 子が条件を偽にして Success で終わると、入り直さない
        [Test]
        public void WhileEvaluatesBeforeEnteringTheChildAgain()
        {
            var condition = new Flag();
            var child = new ScriptedAction();
            child.Behavior = () =>
            {
                condition.Value = child.Ticks < 3;
                return Status.Success;
            };
            var tree = T(new WhileNode(condition, Status.Failure, -1), T(child)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Starts, Is.EqualTo(3));
        }

        // 前の Action と同じ tick に入った Action は次の tick に始まる. その前に偽になれば始まらない
        [Test]
        public void WhileRemovesAnActionThatHasNotStarted()
        {
            var condition = new Flag();
            var child = new ScriptedAction();
            var tree = T(new SequenceNode(), T(new ScriptedAction()), T(new WhileNode(condition, Status.Failure, -1), T(child))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            condition.Value = false;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(child.Starts, Is.EqualTo(0));
            Assert.That(child.Halts, Is.EqualTo(0));
        }
    }
}
