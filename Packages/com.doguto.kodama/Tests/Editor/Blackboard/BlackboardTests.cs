using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class BlackboardTests
    {
        static SlotLayout Layout(params BlackboardKey[] keys) => new SlotLayout(keys);

        static BlackboardKey Key<T>(string name) => new BlackboardKey(name, SlotType<T>.Instance);

        [Test]
        public void GetReturnsWhatWasSet()
        {
            var blackboard = new Blackboard();
            blackboard.Set("hp", 100);
            blackboard.Set("hp", 80);

            Assert.That(blackboard.Get<int>("hp"), Is.EqualTo(80));
        }

        [Test]
        public void GettingAMissingKeyIsAnError() =>
            Assert.Throws<KeyNotFoundException>(() => new Blackboard().Get<int>("hp"));

        [Test]
        public void KeyHasOneType()
        {
            var blackboard = new Blackboard();
            blackboard.Set("hp", 100);

            Assert.Throws<ArgumentException>(() => blackboard.Get<float>("hp"));
            Assert.Throws<ArgumentException>(() => blackboard.Set("hp", 1.5f));
            Assert.That(blackboard.Get<int>("hp"), Is.EqualTo(100));
        }

        // 初期値やロードした値を入れてから、ツリーを作れる
        [Test]
        public void TreeSeesValuesSetBeforeIt()
        {
            var blackboard = new Blackboard();
            blackboard.Set("hp", 100);

            var slots = blackboard.Allocate(Layout(Key<int>("hp")));

            Assert.That(((Slot<int>)slots[0]).Value, Is.EqualTo(100));
        }

        [Test]
        public void TreeCreatesKeysThatAreNotSet()
        {
            var blackboard = new Blackboard();

            blackboard.Allocate(Layout(Key<int>("hp")));

            Assert.That(blackboard.Get<int>("hp"), Is.EqualTo(0));
        }

        [Test]
        public void ValuesSetFromOutsideReachTheTree()
        {
            var blackboard = new Blackboard();
            var slot = (Slot<int>)blackboard.Allocate(Layout(Key<int>("hp")))[0];
            var version = slot.Version;

            blackboard.Set("hp", 50);

            Assert.That(slot.Value, Is.EqualTo(50));
            Assert.That(slot.Version, Is.Not.EqualTo(version));
        }

        [Test]
        public void ValuesWrittenByTheTreeCanBeRead()
        {
            var blackboard = new Blackboard();
            var slot = (Slot<int>)blackboard.Allocate(Layout(Key<int>("hp")))[0];

            slot.Value = 30;

            Assert.That(blackboard.Get<int>("hp"), Is.EqualTo(30));
        }

        [Test]
        public void KeyOfAnotherTypeIsAnErrorWhenTheTreeIsCreated()
        {
            var blackboard = new Blackboard();
            blackboard.Set("hp", 1.5f);

            var error = Assert.Throws<KodamaBuildException>(() => blackboard.Allocate(Layout(Key<int>("hp"))));
            Assert.That(error.Message, Does.Contain("hp"));
        }

        // ホットリロードで同じ Blackboard からツリーを作り直しても、値は引き継ぐ
        [Test]
        public void TreeCreatedAgainKeepsTheValues()
        {
            var blackboard = new Blackboard();
            var first = (Slot<int>)blackboard.Allocate(Layout(Key<int>("hp")))[0];
            first.Value = 30;

            var second = blackboard.Allocate(Layout(Key<string>("name"), Key<int>("hp")));

            Assert.That(((Slot<int>)second[1]).Value, Is.EqualTo(30));
        }
    }
}
