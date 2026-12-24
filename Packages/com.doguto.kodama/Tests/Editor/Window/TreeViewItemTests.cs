using System.Linq;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class TreeViewItemTests
    {
        static string Dump(TreeViewItem item)
        {
            var children = item.Children.Count == 0 ? "" : "(" + string.Join(" ", item.Children.Select(Dump)) + ")";
            return item.Status + children;
        }

        static string Tick(Tree tree, TreeViewItem root)
        {
            tree.Tick();
            root.Refresh();
            return Dump(root);
        }

        [Test]
        public void ShowsTheStatusOfEachNode()
        {
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = new TestTree(
                new TestSequence(),
                new TestTree(new TestInverter(), new TestTree(new Fail())),
                new TestTree(action),
                new TestTree(new Quick())).Build();
            var root = TreeViewItem.Create(tree);
            root.Refresh();
            Assert.That(Dump(root), Is.EqualTo("Idle(Idle(Idle) Idle Idle)"));

            Assert.That(Tick(tree, root), Is.EqualTo("Running(Success(Failure) Running Idle)"));
            action.Behavior = () => Status.Success;
            Assert.That(Tick(tree, root), Is.EqualTo("Success(Success(Failure) Success Success)"));
        }

        [Test]
        public void HidesTheResultsOfThePreviousRun()
        {
            var action = new ScriptedAction();
            var tree = new TestTree(new TestSequence(), new TestTree(action), new TestTree(new TestInverter(), new TestTree(new Fail()))).Build();
            var root = TreeViewItem.Create(tree);
            Assert.That(Tick(tree, root), Is.EqualTo("Success(Success Success(Failure))"));

            tree.Reset();
            action.Behavior = () => Status.Running;
            Assert.That(Tick(tree, root), Is.EqualTo("Running(Running Idle(Idle))"));
        }

        [Test]
        public void ShowsHaltedNodesAsIdle()
        {
            var guard = new StopWhen();
            var action = new ScriptedAction { Behavior = () => Status.Running };
            var tree = new TestTree(guard, new TestTree(new TestSequence(), new TestTree(new Quick()), new TestTree(action))).Build();
            var root = TreeViewItem.Create(tree);
            Assert.That(Tick(tree, root), Is.EqualTo("Running(Running(Success Running))"));

            guard.Stop = true;
            Assert.That(Tick(tree, root), Is.EqualTo("Failure(Idle(Idle Idle))"));
        }

        [Test]
        public void ShowsTheNodesMergedByTheOptimizer()
        {
            const string xml = @"<Kodama><Tree id='A'>
  <Sequence>
    <Script code='x = 1'/>
    <Fallback>
      <If if='x == 2' else='Failure'><Sleep milliseconds='1'/></If>
      <AlwaysSuccess/>
    </Fallback>
  </Sequence>
</Tree></Kodama>";
            var tree = KodamaBuilder.Build(new[] { new KodamaSource("a.xml", xml) }, "A").Instantiate(new Blackboard(), new InjectTable());
            var root = TreeViewItem.Create(tree);
            tree.Tick();
            root.Refresh();

            Assert.That(root.Node.Name, Is.EqualTo("Sequence"));
            Assert.That(root.Node.Location.ToString(), Is.EqualTo("a.xml:2:3"));
            Assert.That(root.Status, Is.EqualTo(Status.Success));
            var script = root.Children[0];
            Assert.That(script.Node.Name, Is.EqualTo("Script"));
            Assert.That(script.Node.Location.ToString(), Is.EqualTo("a.xml:3:5"));
            Assert.That(script.Status, Is.EqualTo(Status.Success));
        }

        [Test]
        public void ShowsTheChildrenOfSyncNodes()
        {
            var tree = new TestTree(new SyncSequenceNode { Children = new Node[] { new Quick(), new Fail(), new Quick() } }).Build();
            var root = TreeViewItem.Create(tree);
            Assert.That(Tick(tree, root), Is.EqualTo("Failure(Success Failure Idle)"));
        }
    }
}
