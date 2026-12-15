using NUnit.Framework;

namespace Kodama.Tests
{
    public sealed class KodamaBuildExceptionTests
    {
        [Test]
        public void PrefixesMessageWithLocation()
        {
            var error = new KodamaBuildException(new Location("main.kodama.xml", 3, 14), "unknown node type 'Foo'");
            Assert.That(error.Message, Is.EqualTo("main.kodama.xml:3:14: unknown node type 'Foo'"));
            Assert.That(error.Location.HasValue, Is.True);
            Assert.That(error.Location.Value.Line, Is.EqualTo(3));
        }

        [Test]
        public void KeepsMessageWithoutLocation()
        {
            var error = new KodamaBuildException("build requires the id of the tree to run");
            Assert.That(error.Message, Is.EqualTo("build requires the id of the tree to run"));
            Assert.That(error.Location.HasValue, Is.False);
        }
    }
}
