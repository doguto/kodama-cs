using NUnit.Framework;

namespace Kodama.Tests
{
    public class CheckTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        [Test]
        public void CheckStopsTheRunningChild()
        {
            var stopWhen = new StopWhen();
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(stopWhen, T(action)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(action.Ticks, Is.EqualTo(2));

            stopWhen.Stop = true;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(action.Ticks, Is.EqualTo(2));
            Assert.That(action.Halts, Is.EqualTo(1));
            // 自分の Check で終わったので Halt されない
            Assert.That(stopWhen.Halts, Is.EqualTo(0));
            Assert.That(tree.GetRunningPath(), Is.Empty);
        }

        [Test]
        public void HaltReachesTheChildBeforeTheCheckingNode()
        {
            var stopWhen = new StopWhen();
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(stopWhen, T(action)).Build();

            tree.Tick();
            tree.Halt();

            Assert.That(action.Halts, Is.EqualTo(1));
            Assert.That(stopWhen.Halts, Is.EqualTo(1));
        }

        [Test]
        public void CheckIsNotCalledOnTheTickItEnters()
        {
            var stopWhen = new StopWhen();
            var tree = T(stopWhen, T(new ScriptedAction { Behavior = () => Status.Running })).Build();

            tree.Tick();
            Assert.That(stopWhen.Checks, Is.EqualTo(0));

            tree.Tick();
            Assert.That(stopWhen.Checks, Is.EqualTo(1));
        }

        [Test]
        public void OuterIsCheckedBeforeInner()
        {
            var outer = new StopWhen();
            var inner = new StopWhen();
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(outer, T(inner, T(action))).Build();

            tree.Tick();
            outer.Stop = true;
            inner.Stop = true;

            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(outer.Checks, Is.EqualTo(1));
            Assert.That(inner.Checks, Is.EqualTo(0));
            Assert.That(inner.Halts, Is.EqualTo(1));
            Assert.That(action.Halts, Is.EqualTo(1));
        }

        // 内が止めただけなら外はやり直さず、同じ tick に次の Action へ進む
        [Test]
        public void InnerStopMovesOnInTheSameTick()
        {
            var inner = new StopWhen();
            var first = new ScriptedAction();
            var second = new ScriptedAction { Behavior = () => Status.Running };
            var third = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new StopWhen(), T(new TestSequence(), T(first), T(new TestFallback(), T(inner, T(second)), T(third)))).Build();

            tree.Tick();
            tree.Tick();
            Assert.That(second.Ticks, Is.EqualTo(1));

            inner.Stop = true;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(second.Halts, Is.EqualTo(1));
            Assert.That(third.Ticks, Is.EqualTo(1));
            Assert.That(first.Ticks, Is.EqualTo(1));
        }

        [Test]
        public void PushedActionIsRemovedBeforeItStarts()
        {
            var stopWhen = new StopWhen();
            var second = new ScriptedAction();
            var tree = T(new TestSequence(), T(new ScriptedAction()), T(stopWhen, T(second))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(second.Starts, Is.EqualTo(0));

            stopWhen.Stop = true;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(second.Starts, Is.EqualTo(0));
            Assert.That(second.Halts, Is.EqualTo(0));
        }
    }
}
