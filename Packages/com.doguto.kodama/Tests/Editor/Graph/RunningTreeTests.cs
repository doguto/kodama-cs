using System.Linq;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class RunningTreeTests
    {
        const string Path = "a.xml";
        const string Text = @"<Kodama>
  <Tree id='Main'>
    <Sequence>
      <SubTree id='Rest' time='0'/>
      <SubTree id='Twice'/>
    </Sequence>
  </Tree>
  <Tree id='Twice'>
    <Sequence>
      <Sequence>
        <SubTree id='Rest' time='0'/>
        <SubTree id='Rest' time='100000'/>
      </Sequence>
    </Sequence>
  </Tree>
  <Tree id='Rest'>
    <Sleep milliseconds='{time}'/>
  </Tree>
</Kodama>";

        static XmlTextElement GetTree(string text, string id) => XmlTextDocument.Parse(text, Path).Root.Children.Single(tree => tree.GetAttribute("id").Value == id);

        static RunningTree Run(string text, string id, int tickCount = 1)
        {
            var tree = KodamaBuilder.Build(new[] { new KodamaSource(Path, text) }, id).Instantiate(new Blackboard(), new InjectTable());
            var running = new RunningTree(tree, path => path == Path ? text : null);
            for (var i = 0; i < tickCount; i++)
            {
                tree.Tick();
            }
            running.Refresh();
            return running;
        }

        static string Describe(RunningTree running, string id, string call, string shown = Text)
        {
            var nodes = running.Match(Path, GetTree(shown, id), call);
            return nodes == null ? null : string.Join(" ", nodes.Select(node => node.Count == 0 ? "-" : RunningNode.GetStatus(node).ToString()));
        }

        [Test]
        public void TellsCallsOfTheSameTreeApart()
        {
            // 1 tick に進むアクションは 1 つ
            var running = Run(Text, "Main", 3);

            Assert.That(running.GetCalls(Path, "Rest"), Is.EqualTo(new[] { "a.xml:4:7", "a.xml:11:9\na.xml:5:7", "a.xml:12:9\na.xml:5:7" }));
            Assert.That(string.Join(" ", running.GetCalls(Path, "Rest").Select(call => Describe(running, "Rest", call))), Is.EqualTo("Success Success Running"));
        }

        [Test]
        public void FollowsSubTrees()
        {
            var running = Run(Text, "Main");
            var twice = running.GetCallInto(Path, GetTree(Text, "Main"), 2, "");
            var rest = running.GetCallInto(Path, GetTree(Text, "Twice"), 3, twice);

            Assert.That(twice, Is.EqualTo("a.xml:5:7"));
            Assert.That(rest, Is.EqualTo("a.xml:12:9\na.xml:5:7"));
        }

        [Test]
        public void MarksNodesRemovedByTheOptimizer()
        {
            // Twice の Sequence は Main の Sequence に平らにされる
            var running = Run(Text, "Main");

            Assert.That(Describe(running, "Twice", "a.xml:5:7"), Is.EqualTo("- - Running Idle"));
        }

        [Test]
        public void ShowsTheStatusOfCalledTrees()
        {
            Assert.That(Describe(Run(Text, "Main"), "Main", ""), Is.EqualTo("Running Success Running"));
            Assert.That(Describe(Run(Text, "Main", 3), "Twice", "a.xml:5:7"), Is.EqualTo("- - Success Running"));
        }

        [Test]
        public void MatchesWhileTheShapeIsTheSame()
        {
            var running = Run(Text, "Main");

            Assert.That(Describe(running, "Main", "", Text.Replace("'0'", "'123456'").Replace("<Kodama>", "<Kodama>\n\n")), Is.EqualTo("Running Success Running"));
            Assert.That(Describe(running, "Main", "", Text.Replace("<SubTree id='Twice'/>", "")), Is.Null);
        }

        [Test]
        public void FindsTheEntryTreeThroughSubTrees()
        {
            var running = Run("<Kodama><Tree id='A'><SubTree id='B'/></Tree><Tree id='B'><Sleep milliseconds='1'/></Tree></Kodama>", "A");

            Assert.That(running.EntryPath, Is.EqualTo(Path));
            Assert.That(running.EntryTreeId, Is.EqualTo("A"));
        }

        [Test]
        public void IgnoresTreesWithoutFiles()
        {
            var tree = KodamaBuilder.Build(new[] { new KodamaSource(Path, Text) }, "Main").Instantiate(new Blackboard(), new InjectTable());
            var running = new RunningTree(tree, _ => null);

            Assert.That(running.EntryPath, Is.Null);
            Assert.That(running.GetCalls(Path, "Main"), Is.Empty);
        }
    }
}
