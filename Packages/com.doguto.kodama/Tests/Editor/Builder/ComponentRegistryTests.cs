using System;
using NUnit.Framework;

namespace Kodama.Tests
{
    // ComponentRegistry は全体で 1 つなので、テストごとに別の名前を使う
    public class ComponentRegistryTests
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
            ComponentRegistry.Add("ComponentRegistryTests.Found", ComponentCategory.Action, Wait.Ports, () => new Wait());

            var schema = ComponentRegistry.GetSchema("ComponentRegistryTests.Found");

            Assert.That(schema.Category, Is.EqualTo(ComponentCategory.Action));
            Assert.That(schema.Ports, Is.SameAs(Wait.Ports));
            Assert.That(schema.Factory(), Is.TypeOf<Wait>());
        }

        [Test]
        public void UnknownNameHasNoSchema()
        {
            Assert.That(ComponentRegistry.GetSchema("ComponentRegistryTests.Unknown"), Is.Null);
        }

        // ドメインのリロードなしで Play し直すと、同じ登録が再び走る
        [Test]
        public void AddingTheSameNodeAgainIsAllowed()
        {
            ComponentRegistry.Add("ComponentRegistryTests.Again", ComponentCategory.Action, Wait.Ports, () => new Wait());

            Assert.DoesNotThrow(() => ComponentRegistry.Add("ComponentRegistryTests.Again", ComponentCategory.Action, Wait.Ports, () => new Wait()));
        }

        [Test]
        public void AnotherNodeWithTheSameNameIsAnError()
        {
            ComponentRegistry.Add("ComponentRegistryTests.Taken", ComponentCategory.Action, Wait.Ports, () => new Wait());

            Assert.Throws<ArgumentException>(() => ComponentRegistry.Add("ComponentRegistryTests.Taken", ComponentCategory.Action, Sleep.Ports, () => new Sleep()));
        }

        [TestCase("AlwaysSuccess")]
        [TestCase("AlwaysFailure")]
        [TestCase("Sleep")]
        [TestCase("Wait")]
        public void BuiltinNamesAreTaken(string name)
        {
            Assert.Throws<ArgumentException>(() => ComponentRegistry.Add(name, ComponentCategory.Action, Wait.Ports, () => new Wait()));
        }

        // 式は副作用を持たないので、ScriptFunction は出力のポートを持てない
        [Test]
        public void ScriptFunctionWithAnOutputPortIsAnError()
        {
            var ports = new[] { PortSchema.In<int>("x"), PortSchema.Out<bool>("seen") };

            var exception = Assert.Throws<ArgumentException>(() => ComponentRegistry.Add("ComponentRegistryTests.Seen", ComponentCategory.ScriptFunction, ports, () => null));
            Assert.That(exception.Message, Is.EqualTo("script function 'ComponentRegistryTests.Seen' cannot have the output port 'seen'"));
        }
    }
}
