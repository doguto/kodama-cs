using NUnit.Framework;

namespace Kodama.Tests
{
    public sealed class LocationTests
    {
        [Test]
        public void FormatsFileLineAndColumn()
        {
            Assert.That(new Location("main.kodama.xml", 3, 14).ToString(), Is.EqualTo("main.kodama.xml:3:14"));
        }

        [Test]
        public void OmitsFileWhenUnknown()
        {
            Assert.That(new Location(null, 3, 14).ToString(), Is.EqualTo("3:14"));
        }
    }
}
