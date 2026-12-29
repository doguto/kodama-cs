using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class TreeTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        [Test]
        public void SequenceResumesFromTheRunningChild()
        {
            var actions = new[] { new ScriptedAction(), new ScriptedAction(), new ScriptedAction() };
            var count = 0;
            actions[1].Behavior = () => ++count < 3 ? Status.Running : Status.Success;
            var tree = T(new TestSequence(), T(actions[0]), T(actions[1]), T(actions[2])).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(actions[0].Ticks, Is.EqualTo(1));
            Assert.That(actions[1].Ticks, Is.EqualTo(0));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(actions[1].Ticks, Is.EqualTo(3));
            Assert.That(actions[2].Ticks, Is.EqualTo(0));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(actions[0].Ticks, Is.EqualTo(1));
            Assert.That(actions[2].Ticks, Is.EqualTo(1));
        }

        [Test]
        public void OnlyOneActionIsTickedPerTick()
        {
            var first = new ScriptedAction();
            var second = new ScriptedAction();
            var tree = T(new TestSequence(), T(first), T(second)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(first.Ticks, Is.EqualTo(1));
            Assert.That(second.Starts, Is.EqualTo(0));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(second.Starts, Is.EqualTo(1));
            Assert.That(second.Ticks, Is.EqualTo(1));
        }

        [Test]
        public void ChainActionsStartsTheNextActionInTheSameTick()
        {
            var count = 0;
            var first = new ScriptedAction { Behavior = () => ++count < 3 ? Status.Running : Status.Success };
            var second = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new TestSequence(), T(first), T(second)).Build(true);

            tree.Tick();
            tree.Tick();
            Assert.That(second.Starts, Is.EqualTo(0));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(first.Ticks, Is.EqualTo(3));
            Assert.That(second.Ticks, Is.EqualTo(1));

            tree.Tick();
            Assert.That(second.Starts, Is.EqualTo(1));
            Assert.That(second.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void PushedActionIsNotHaltedBeforeItStarts()
        {
            var second = new ScriptedAction();
            var tree = T(new TestSequence(), T(new ScriptedAction()), T(second)).Build();

            tree.Tick();
            tree.Halt();

            Assert.That(second.Starts, Is.EqualTo(0));
            Assert.That(second.Halts, Is.EqualTo(0));
        }

        [Test]
        public void SyncActionsRunInTheSameTick()
        {
            var quicks = new[] { new Quick(), new Quick(), new Quick() };
            var action = new ScriptedAction();
            var tree = T(new TestSequence(), T(quicks[0]), T(action), T(quicks[1]), T(new TestInverter(), T(new TestInverter(), T(quicks[2])))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(action.Ticks, Is.EqualTo(1));
            Assert.That(quicks[2].Ticks, Is.EqualTo(1));
        }

        [Test]
        public void HaltStopsTheRunningAction()
        {
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new TestSequence(), T(new TestInverter(), T(new TestSequence(), T(action)))).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));

            tree.Halt();
            Assert.That(tree.IsRunning, Is.False);
            Assert.That(action.Halts, Is.EqualTo(1));
        }

        [Test]
        public void HaltGoesFromTheHeadToTheRoot()
        {
            var log = new List<string>();
            var root = new TestSequence { Log = log, Name = "0" };
            var middle = new TestSequence { Log = log, Name = "1" };
            var head = new Mark("2", log) { Throws = true };
            var tree = T(root, T(middle, T(head))).Build();

            Assert.Throws<InvalidOperationException>(() => tree.Tick());
            tree.Halt();

            Assert.That(log, Is.EqualTo(new[] { "t2", "h2", "h1", "h0" }));
        }

        // 例外を投げたノードは先端に残り、次の tick にまた Tick される
        [Test]
        public void ThrowingNodeIsTickedAgain()
        {
            var log = new List<string>();
            var tree = T(new TestSequence(), T(new Mark("1", log)), T(new Mark("2", log) { Throws = true }), T(new Mark("3", log))).Build();

            Assert.Throws<InvalidOperationException>(() => tree.Tick());
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));

            Assert.That(log, Is.EqualTo(new[] { "t1", "t2", "t2", "t3" }));
        }

        [Test]
        public void StayingNodeIsTickedAgainNextTick()
        {
            var hold = new Hold { Count = 2 };
            var tree = T(new TestSequence(), T(new Quick()), T(hold)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(hold.Ticks, Is.EqualTo(3));
        }

        [Test]
        public void TreeIsRunningBeforeTheFirstTick()
        {
            var action = new ScriptedAction();
            var tree = T(action).Build();

            Assert.That(tree.IsRunning, Is.True);

            tree.Halt();
            Assert.That(tree.IsRunning, Is.False);
            Assert.That(action.Starts, Is.EqualTo(0));
            Assert.That(action.Halts, Is.EqualTo(0));
        }

        [Test]
        public void FinishedTreeReturnsIdleUntilReset()
        {
            var action = new ScriptedAction();
            var tree = T(action).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(tree.IsRunning, Is.False);
            Assert.That(tree.Tick(), Is.EqualTo(Status.Idle));
            Assert.That(action.Ticks, Is.EqualTo(1));

            tree.Reset();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(action.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void ResetHaltsTheRunningNodesAndStartsOver()
        {
            var first = new ScriptedAction();
            var second = new ScriptedAction { Behavior = () => Status.Running };
            var tree = T(new TestSequence(), T(first), T(second)).Build();

            tree.Tick();
            tree.Tick();
            tree.Reset();

            Assert.That(second.Halts, Is.EqualTo(1));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(first.Ticks, Is.EqualTo(2));
        }
    }
}
