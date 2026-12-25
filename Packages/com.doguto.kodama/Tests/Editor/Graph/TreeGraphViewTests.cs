using System.Linq;
using Kodama.Editor;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Kodama.Tests
{
    public class TreeGraphViewTests
    {
        static GraphNodeView[] Show(string tree)
        {
            var graph = new TreeGraphView();
            graph.Show(XmlTextDocument.Parse($"<Kodama><Tree id='Main'>{tree}</Tree></Kodama>", "t.xml").Root.Children[0], true);
            return graph.nodes.ToList().Cast<GraphNodeView>().ToArray();
        }

        static string[] TextsOf(GraphNodeView node) => node.Query<PortField>().ToList().Select(field => field.Text).ToArray();

        [Test]
        public void ShowsNodesConnectedToTheirParents()
        {
            var nodes = Show("<Variable name='x' type='int'/><Sequence><Sleep milliseconds='10'/><Inverter><AlwaysSuccess/></Inverter></Sequence>");

            Assert.That(nodes.Select(node => node.title), Is.EquivalentTo(new[] { "Sequence", "Sleep", "Inverter", "AlwaysSuccess" }));
            foreach (var node in nodes)
            {
                var parents = node.Input.connections.Select(edge => ((GraphNodeView)edge.output.node).Element);
                Assert.That(parents, Is.EqualTo(node.Element.Parent.Name == "Tree" ? new XmlTextElement[0] : new[] { node.Element.Parent }));
            }
        }

        [Test]
        public void ShowsTheRolesOfChildren()
        {
            string[] Captions(string tree) => Show(tree).Where(node => node.Element.Parent.Name != "Tree").Select(node => node.Q<Label>(className: "kodama-caption")?.text).ToArray();

            Assert.That(Captions("<Switch2 variable='{x}' case_1='a' case_2='b'><AlwaysSuccess/><AlwaysSuccess/><AlwaysFailure/></Switch2>"), Is.EquivalentTo(new[] { "a", "b", "default" }));
            Assert.That(Captions("<IfElse if='true'><AlwaysSuccess/><AlwaysFailure/></IfElse>"), Is.EquivalentTo(new[] { "then", "else" }));
            Assert.That(Captions("<Sequence><AlwaysSuccess/></Sequence>"), Is.EqualTo(new string[] { null }));
        }

        [Test]
        public void ShowsUnregisteredNodesAsWritten()
        {
            var nodes = Show("<NotRegistered speed='1'><AlwaysSuccess/></NotRegistered>");

            Assert.That(GraphNodeKinds.Get("NotRegistered"), Is.EqualTo(GraphNodeKind.Unknown));
            var node = nodes.Single(item => item.title == "NotRegistered");
            Assert.That(TextsOf(node), Is.EqualTo(new[] { "1" }));
            Assert.That(node.Output.connections.Count(), Is.EqualTo(1));
        }

        [Test]
        public void TitlesSubTreesWithTheirIds()
        {
            var node = Show("<SubTree id='Chase' target='{player}'/>").Single();

            Assert.That(node.title, Is.EqualTo("Chase"));
            Assert.That(TextsOf(node), Is.EqualTo(new[] { "{player}" }));
        }

        [Test]
        public void KeepsNodesWhenOnlyValuesChange()
        {
            var graph = new TreeGraphView();
            XmlTextElement Parse(string tree) => XmlTextDocument.Parse($"<Kodama><Tree id='A'>{tree}</Tree></Kodama>", "t.xml").Root.Children[0];
            graph.Show(Parse("<Sequence><Sleep milliseconds='10'/></Sequence>"), true);
            var before = graph.nodes.ToList();

            graph.Show(Parse("<Sequence><Sleep milliseconds='20'/></Sequence>"), false);
            Assert.That(graph.nodes.ToList(), Is.EqualTo(before));
            Assert.That(before.Cast<GraphNodeView>().SelectMany(TextsOf), Is.EqualTo(new[] { "20" }));

            graph.Show(Parse("<Sequence><Sleep milliseconds='20'/><AlwaysSuccess/></Sequence>"), false);
            Assert.That(graph.nodes.ToList().Count, Is.EqualTo(3));
        }

        [Test]
        public void ReplacesTheShownTree()
        {
            var graph = new TreeGraphView();
            var root = XmlTextDocument.Parse("<Kodama><Tree id='A'><Sequence><AlwaysSuccess/></Sequence></Tree><Tree id='B'><AlwaysFailure/></Tree></Kodama>", "t.xml").Root;
            graph.Show(root.Children[0], true);
            graph.Show(root.Children[1], true);

            Assert.That(graph.nodes.ToList().Select(node => node.title), Is.EqualTo(new[] { "AlwaysFailure" }));
            Assert.That(graph.edges.ToList(), Is.Empty);

            graph.Show(null, true);
            Assert.That(graph.nodes.ToList(), Is.Empty);
        }
    }
}
