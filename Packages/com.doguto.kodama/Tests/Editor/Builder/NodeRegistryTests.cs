using System;
using NUnit.Framework;

namespace Kodama.Tests
{
    // NodeRegistry は全体で 1 つなので、テストごとに別の名前を使う
    public class NodeRegistryTests
    {
        sealed class Wait : KodamaComponent
        {
            public static readonly PortSchema[] Ports = { PortSchema.In<float>("seconds") };
        }

        sealed class Sleep : KodamaComponent
        {
            public static readonly PortSchema[] Ports = { PortSchema.In<float>("seconds") };
        }

        [Test]
        public void AddedNodeIsFoundByName()
        {
            NodeRegistry.Add("NodeRegistryTests.Found", NodeCategory.Action, Wait.Ports, () => new Wait());

            var schema = NodeRegistry.GetSchema("NodeRegistryTests.Found");

            Assert.That(schema.Category, Is.EqualTo(NodeCategory.Action));
            Assert.That(schema.Ports, Is.SameAs(Wait.Ports));
            Assert.That(schema.Factory(), Is.TypeOf<Wait>());
        }

        [Test]
        public void UnknownNameHasNoSchema()
        {
            Assert.That(NodeRegistry.GetSchema("NodeRegistryTests.Unknown"), Is.Null);
        }

        // ドメインのリロードなしで Play し直すと、同じ登録が再び走る
        [Test]
        public void AddingTheSameNodeAgainIsAllowed()
        {
            NodeRegistry.Add("NodeRegistryTests.Again", NodeCategory.Action, Wait.Ports, () => new Wait());

            Assert.DoesNotThrow(() => NodeRegistry.Add("NodeRegistryTests.Again", NodeCategory.Action, Wait.Ports, () => new Wait()));
        }

        [Test]
        public void AnotherNodeWithTheSameNameIsAnError()
        {
            NodeRegistry.Add("NodeRegistryTests.Taken", NodeCategory.Action, Wait.Ports, () => new Wait());

            Assert.Throws<ArgumentException>(() => NodeRegistry.Add("NodeRegistryTests.Taken", NodeCategory.Action, Sleep.Ports, () => new Sleep()));
        }
    }
}
