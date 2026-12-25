using System.Linq;
using Kodama.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class GraphEditTests
    {
        GraphEdit edit;

        void Open(string body, params string[] fragments)
        {
            var document = XmlTextDocument.Parse("<Kodama>\n  <Tree id=\"T\">\n" + body + "  </Tree>\n</Kodama>\n", "t.xml");
            edit = new GraphEdit(document, document.Root.Children[0], fragments.Select(text => new GraphFragment(text, default)));
        }

        // 名前で最初に見つかる要素. ツリーになければ、つながっていない部分木から
        XmlTextElement Find(string name)
        {
            foreach (var root in new[] { edit.Document.Root }.Concat(edit.Fragments.Select(fragment => fragment.Document.Root)))
            {
                var found = Find(root, name);
                if (found != null) return found;
            }
            return null;
        }

        static XmlTextElement Find(XmlTextElement element, string name)
            => element.Name == name ? element : element.Children.Select(child => Find(child, name)).FirstOrDefault(found => found != null);

        void AssertBody(string body) => Assert.That(edit.Document.Text, Is.EqualTo("<Kodama>\n  <Tree id=\"T\">\n" + body + "  </Tree>\n</Kodama>\n"));

        void AssertFragments(params string[] texts) => Assert.That(edit.Fragments.Select(fragment => fragment.Document.Text), Is.EqualTo(texts));

        const string Sequence = "    <Sequence>\n      <A/>\n      <!-- b -->\n      <B/>\n      <C/>\n    </Sequence>\n";

        [Test]
        public void AddsTheRootToAnEmptyTree()
        {
            Open("");
            edit.Add("<Sequence/>", default);

            AssertBody("    <Sequence/>\n");
            edit.Add("<A/>", new Vector2(1, 2));
            AssertFragments("<A/>");
            Assert.That(edit.Fragments[0].Position, Is.EqualTo(new Vector2(1, 2)));
        }

        [Test]
        public void ConnectsAFragment()
        {
            Open(Sequence, "<!-- x -->\n<X/>");
            edit.Connect(Find("X"), Find("Sequence"), 1, default);

            AssertBody("    <Sequence>\n      <A/>\n      <!-- x -->\n      <X/>\n      <!-- b -->\n      <B/>\n      <C/>\n    </Sequence>\n");
            AssertFragments();
        }

        [Test]
        public void MovesBetweenParentsInTheTree()
        {
            Open("    <Sequence>\n      <A/>\n      <Fallback>\n        <B/>\n      </Fallback>\n    </Sequence>\n");
            edit.Connect(Find("A"), Find("Fallback"), 1, default);

            AssertBody("    <Sequence>\n      <Fallback>\n        <B/>\n        <A/>\n      </Fallback>\n    </Sequence>\n");
        }

        [Test]
        public void DoesNotConnectANodeUnderItself()
        {
            Open("    <Sequence><Fallback><A/></Fallback></Sequence>\n");
            edit.Connect(Find("Sequence"), Find("Fallback"), 0, default);

            AssertBody("    <Sequence><Fallback><A/></Fallback></Sequence>\n");
        }

        [Test]
        public void ReplacesTheChildOfADecorator()
        {
            Open("    <Inverter>\n      <A/>\n    </Inverter>\n", "<X/>");
            edit.Connect(Find("X"), Find("Inverter"), 0, new Vector2(5, 6));

            AssertBody("    <Inverter>\n      <X/>\n    </Inverter>\n");
            AssertFragments("<A/>");
            Assert.That(edit.Fragments[0].Position, Is.EqualTo(new Vector2(5, 6)));
        }

        [Test]
        public void MakesTheNewParentOfTheRootTheRoot()
        {
            Open("    <Variable name=\"v\" type=\"int\"/>\n    <Sequence/>\n", "<Inverter/>");
            edit.Connect(Find("Sequence"), Find("Inverter"), 0, default);

            Assert.That(Find("Tree").Children.Select(child => child.Name), Is.EqualTo(new[] { "Variable", "Inverter" }));
            Assert.That(Find("Inverter").Children.Single().Name, Is.EqualTo("Sequence"));
            AssertFragments();
        }

        [Test]
        public void WrapsANode()
        {
            Open(Sequence);
            edit.Wrap(Find("B"), "<Inverter/>");

            Assert.That(Find("Sequence").Children.Select(child => child.Name), Is.EqualTo(new[] { "A", "Inverter", "C" }));
            Assert.That(Find("Inverter").Children.Single().Name, Is.EqualTo("B"));
            Assert.That(edit.Document.Text, Does.Contain("<!-- b -->"));
        }

        [Test]
        public void ChangesTheRoot()
        {
            Open(Sequence);
            edit.SetRoot(Find("B"), default);

            AssertBody("    <!-- b -->\n    <B/>\n");
            AssertFragments("<Sequence>\n  <A/>\n  <C/>\n</Sequence>");
        }

        [Test]
        public void DeletesAndDetachesTogether()
        {
            Open(Sequence);
            var c = Find("C");
            edit.Delete(new[] { Find("A"), Find("B") }, new[] { (c, Vector2.zero) });

            Assert.That(Find("Sequence").Children, Is.Empty);
            AssertFragments("<C/>");
        }

        [Test]
        public void DetachesNestedNodes()
        {
            Open("    <Sequence>\n      <Fallback>\n        <A/>\n      </Fallback>\n    </Sequence>\n");
            edit.Delete(new XmlTextElement[0], new[] { (Find("Fallback"), Vector2.zero), (Find("A"), Vector2.zero) });

            Assert.That(edit.Fragments.Select(fragment => fragment.Document.Root.Name), Is.EqualTo(new[] { "A", "Fallback" }));
            Assert.That(Find("Fallback").Children, Is.Empty);
        }

        [Test]
        public void DuplicatesBesideTheOriginal()
        {
            Open(Sequence);
            var nodes = new[] { Find("A"), Find("C"), Find("Sequence") };
            edit.Duplicate(new[] { nodes[0], nodes[1] }, new Vector2[2]);
            Assert.That(Find("Sequence").Children.Select(child => child.Name), Is.EqualTo(new[] { "A", "A", "B", "C", "C" }));

            edit.Duplicate(new[] { Find("Sequence") }, new Vector2[1]);
            Assert.That(edit.Fragments.Count, Is.EqualTo(1));
        }

        [Test]
        public void Reorders()
        {
            Open(Sequence);
            edit.Reorder(new[] { (Find("A"), 2) });
            AssertBody("    <Sequence>\n      <!-- b -->\n      <B/>\n      <C/>\n      <A/>\n    </Sequence>\n");

            edit.Reorder(new[] { (Find("C"), 0), (Find("B"), 2) });
            Assert.That(Find("Sequence").Children.Select(child => child.Name), Is.EqualTo(new[] { "C", "A", "B" }));
        }

        const string Switch = "    <Switch2 variable=\"{x}\" case_1=\"a\" case_2=\"b\">\n      <A/>\n      <B/>\n      <D/>\n    </Switch2>\n";

        string DescribeSwitch()
        {
            var element = Find("Tree").Children[0];
            return element.Name + ":" + string.Join(",", element.Attributes.Skip(1).Select(attribute => attribute.Name.Substring(5) + "=" + attribute.Value))
                + ":" + string.Join(",", element.Children.Select(child => child.Name));
        }

        [Test]
        public void MovesCasesWithTheirChildren()
        {
            Open(Switch);
            edit.Reorder(new[] { (Find("A"), 1) });
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=b,2=a:B,A,D"));

            // default は最後のまま
            edit.Reorder(new[] { (Find("D"), 0) });
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=b,2=a:B,A,D"));
            edit.Reorder(new[] { (Find("B"), 2) });
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=a,2=b:A,B,D"));
        }

        [Test]
        public void AddsAndRemovesCases()
        {
            Open(Switch, "<X/>");
            edit.Connect(Find("X"), Find("Switch2"), 1, default);
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch3:1=a,2=,3=b:A,X,B,D"));

            edit.SetCase(Find("X"), "x");
            edit.Delete(new[] { Find("A") }, new (XmlTextElement, Vector2)[0]);
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=x,2=b:X,B,D"));

            edit.Delete(new[] { Find("D") }, new (XmlTextElement, Vector2)[0]);
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=x,2=b:X,B"));
            edit.Add("<E/>", Find("Switch2"), 0, default);
            Assert.That(DescribeSwitch(), Is.EqualTo("Switch2:1=x,2=b:X,B,E"));
        }

        [Test]
        public void EditsVariables()
        {
            Open("    <A/>\n");
            edit.AddVariable();
            edit.AddVariable();
            AssertBody("    <Variable name=\"variable\" type=\"int\"/>\n    <Variable name=\"variable2\" type=\"int\"/>\n    <A/>\n");

            edit.RemoveVariable(Find("Variable"));
            AssertBody("    <Variable name=\"variable2\" type=\"int\"/>\n    <A/>\n");
        }

        [TestCase("<A/><B/>", 2)]
        [TestCase("<!-- a -->\n<A/>", 1)]
        [TestCase("text", 0)]
        [TestCase("", 0)]
        [TestCase("<A>", 0)]
        [TestCase("<Tree id='x'/>", 0)]
        public void ReadsPastedText(string text, int count)
        {
            Assert.That(GraphEdit.TryReadElements(text, out var elements), Is.EqualTo(count != 0));
            if (count != 0) Assert.That(elements.Count, Is.EqualTo(count));
        }
    }
}
