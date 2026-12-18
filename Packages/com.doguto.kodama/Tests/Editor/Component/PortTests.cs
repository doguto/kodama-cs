using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class PortTests
    {
        static Slot[] Allocate(Blackboard blackboard, params string[] intKeys)
        {
            var keys = new BlackboardKey[intKeys.Length];
            for (var i = 0; i < keys.Length; i++) keys[i] = new BlackboardKey(intKeys[i], SlotType<int>.Instance);
            return blackboard.Allocate(new SlotLayout(keys));
        }

        [Test]
        public void InReadsTheBlackboardValue()
        {
            var blackboard = new Blackboard();
            var portBinder = new PortBinder(Allocate(blackboard, "hp"));
            var hp = portBinder.In<int>(0);

            blackboard.Set("hp", 70);

            Assert.That(hp.Value, Is.EqualTo(70));
        }

        [Test]
        public void OutWritesToTheBlackboard()
        {
            var blackboard = new Blackboard();
            var hp = new PortBinder(Allocate(blackboard, "hp")).Out<int>(0);

            hp.Set(40);

            Assert.That(blackboard.Get<int>("hp"), Is.EqualTo(40));
        }

        // 同じキーにつないだノード同士は、Out で書いた値を In で読む
        [Test]
        public void PortsOnTheSameKeyShareTheValue()
        {
            var slots = Allocate(new Blackboard(), "target");
            var writer = new PortBinder(slots).Out<int>(0);
            var reader = new PortBinder(slots).In<int>(0);

            writer.Set(3);

            Assert.That(reader.Value, Is.EqualTo(3));
        }

        [Test]
        public void VersionChangesOnEveryWrite()
        {
            var slots = Allocate(new Blackboard(), "hp");
            var writer = new PortBinder(slots).Out<int>(0);
            var reader = new PortBinder(slots).In<int>(0);

            var before = reader.Version;
            writer.Set(1);
            var afterFirst = reader.Version;
            writer.Set(1);

            Assert.That(afterFirst, Is.Not.EqualTo(before));
            Assert.That(reader.Version, Is.Not.EqualTo(afterFirst), "changes even when the same value is written");
        }

        [Test]
        public void DefaultValueIsUsedWhenThePortIsOmitted()
        {
            var speed = PortSchema.In<float>("speed", 3.5f);

            var port = new PortBinder(new[] { speed.CreateDefaultSlot() }).In<float>(0);

            Assert.That(port.Value, Is.EqualTo(3.5f));
        }

        // 属性に書けない型の既定値は文字列で書く
        [Test]
        public void DefaultLiteralIsReadWhenThePortIsOmitted()
        {
            var home = PortSchema.InWithLiteral<Vector3>("home", "1, 2, 3");

            var port = new PortBinder(new[] { home.CreateDefaultSlot() }).In<Vector3>(0);

            Assert.That(port.Value, Is.EqualTo(new Vector3(1, 2, 3)));
        }

        [Test]
        public void UnreadableDefaultLiteralIsABuildError()
        {
            var home = PortSchema.InWithLiteral<Vector3>("home", "1, 2");

            Assert.Throws<KodamaBuildException>(() => home.CreateDefaultSlot());
        }

        [Test]
        public void PortWithoutDefaultHasNoDefaultSlot()
        {
            Assert.That(PortSchema.In<float>("speed").CreateDefaultSlot(), Is.Null);
            Assert.That(PortSchema.Out<bool>("arrived").CreateDefaultSlot(), Is.Null);
        }

        [Test]
        public void LiteralIsReadAsThePortType()
        {
            var speed = PortSchema.In<float>("speed");

            var port = new PortBinder(new[] { speed.CreateLiteralSlot("2.5") }).In<float>(0);

            Assert.That(port.Value, Is.EqualTo(2.5f));
            Assert.That(speed.CreateLiteralSlot("fast"), Is.Null);
        }
    }
}
