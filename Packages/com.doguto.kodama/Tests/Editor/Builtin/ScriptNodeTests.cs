using System.Collections.Generic;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class ScriptNodeTests
    {
        sealed class Record : ScriptAssigner
        {
            readonly string name;
            readonly List<string> log;

            public Record(string name, List<string> log)
            {
                this.name = name;
                this.log = log;
            }

            public override void Execute() => log.Add(name);
        }

        static TestTree T(Node node, params TestTree[] children) => new TestTree(node, children);

        // Action の枠を使わないので、前後の Action と同じ tick に進む
        [Test]
        public void ScriptExecutesAssignersInOrderWithoutTheActionSlot()
        {
            var log = new List<string>();
            var script = new ScriptNode(new ScriptAssigner[] { new Record("a", log), new Record("b", log) });
            var last = new ScriptedAction();
            var tree = T(new SequenceNode(), T(script), T(last)).Build();

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(log, Is.EqualTo(new[] { "a", "b" }));
            Assert.That(last.Ticks, Is.EqualTo(1));
        }
    }
}
