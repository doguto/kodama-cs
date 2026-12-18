using System;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class InjectTableTests
    {
        interface ITarget
        {
        }

        class Squad : ITarget
        {
        }

        class EliteSquad : Squad
        {
        }

        [Test]
        public void RequireReturnsWhatWasAdded()
        {
            var squad = new Squad();
            var injectTable = new InjectTable().Add(squad);

            Assert.That(injectTable.Require<Squad>("Attack", "squad"), Is.SameAs(squad));
        }

        [Test]
        public void AddingTheSameTypeTwiceIsAnError()
        {
            var injectTable = new InjectTable().Add(new Squad());

            Assert.Throws<ArgumentException>(() => injectTable.Add(new Squad()));
        }

        [Test]
        public void AddingNullIsAnError() =>
            Assert.Throws<ArgumentNullException>(() => new InjectTable().Add<Squad>(null));

        [Test]
        public void MissingValueIsAnErrorWithTheNodeFieldAndType()
        {
            var error = Assert.Throws<KodamaBuildException>(() => new InjectTable().Require<Squad>("Attack", "squad"));

            Assert.That(error.Message, Does.Contain("Attack.squad"));
            Assert.That(error.Message, Does.Contain(typeof(Squad).ToString()));
        }

        // 基底クラスやインターフェースでは探さない. 何が渡るかを登録のコードから読めるように
        [Test]
        public void TypeMustMatchExactly()
        {
            var injectTable = new InjectTable().Add(new EliteSquad());

            Assert.Throws<KodamaBuildException>(() => injectTable.Require<Squad>("Attack", "squad"));
            Assert.Throws<KodamaBuildException>(() => injectTable.Require<ITarget>("Attack", "target"));
        }

        [Test]
        public void ValueCanBeAddedAsAnInterface()
        {
            var squad = new Squad();
            var injectTable = new InjectTable().Add<ITarget>(squad);

            Assert.That(injectTable.Require<ITarget>("Attack", "target"), Is.SameAs(squad));
        }
    }
}
