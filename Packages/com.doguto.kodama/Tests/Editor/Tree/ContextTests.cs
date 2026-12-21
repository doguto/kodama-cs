using NUnit.Framework;

namespace Kodama.Tests
{
    public class ContextTests
    {
        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        [Test]
        public void ClockIsReadOncePerTick()
        {
            var reader = new ReadNow { Reads = 3 };
            var tree = T(new TestSequence(), T(new Quick()), T(reader)).Build();
            var reads = 0;
            var time = 0.0;
            tree.Context.Clock = () =>
            {
                reads++;
                return time;
            };

            time = 1.5;
            tree.Tick();
            Assert.That(reader.Seen, Is.EqualTo(new[] { 1.5, 1.5, 1.5 }));
            Assert.That(reads, Is.EqualTo(1));

            time = 2.25;
            tree.Tick();
            Assert.That(reader.Seen, Is.EqualTo(new[] { 1.5, 1.5, 1.5, 2.25, 2.25, 2.25 }));
            Assert.That(reads, Is.EqualTo(2));
        }

        [Test]
        public void ClockIsNotReadWithoutNow()
        {
            var tree = T(new TestSequence(), T(new Quick()), T(new ScriptedAction { Behavior = () => Status.Running })).Build();
            var reads = 0;
            tree.Context.Clock = () => ++reads;

            tree.Tick();
            tree.Tick();

            Assert.That(reads, Is.EqualTo(0));
        }
    }
}
