using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class XmlTextDocumentTests
    {
        const string Sample = @"<?xml version=""1.0""?>
<!-- file -->
<Kodama>
  <Tree id=""Main"">
    <Variable name=""hp"" type=""int""/>

    <!-- root -->
    <Fallback>
      <!-- flee
           when weak -->
      <While if='hp &lt; 10 &amp;&amp; near'>
        <Flee/> <!-- run -->
      </While>
      <If if=""near""><Attack power = ""3""/></If>

      <!-- section -->

      <Sequence>
        <Move
          goal=""1,2,3""
          speed=""2""/>
        <Wait/>
      </Sequence>
    </Fallback>
  </Tree>
</Kodama>
";

        static XmlTextDocument Parse(string text) => XmlTextDocument.Parse(text.Replace("\r\n", "\n"), "t.xml");

        [TestCase(4, 4, "Tree", null)]
        [TestCase(11, 8, "While", null)]
        [TestCase(11, 35, "While", "if")]
        [TestCase(14, 22, "Attack", null)]
        [TestCase(21, 18, "Move", "speed")]
        public void FindsTheElementAtALocation(int line, int column, string name, string attributeName)
        {
            var element = Parse(Sample).Find(new Location("t.xml", line, column), out var attribute);

            Assert.That(element.Name, Is.EqualTo(name));
            Assert.That(attribute?.Name, Is.EqualTo(attributeName));
        }

        static XmlTextElement Find(XmlTextDocument document, string name) => All(document.Root).First(element => element.Name == name);

        static IEnumerable<XmlTextElement> All(XmlTextElement element) => element.Children.SelectMany(All).Prepend(element);

        static string Edit(string text, Func<XmlTextDocument, XmlTextDocument> edit) => edit(Parse(text)).Text;

        // 変わった行だけを "-前" "+後" で並べる
        static string[] Diff(Func<XmlTextDocument, XmlTextDocument> edit)
        {
            var document = Parse(Sample);
            var before = document.Text.Split('\n').ToList();
            var after = edit(document).Text.Split('\n').ToList();
            while (before.Count > 0 && after.Count > 0 && before[0] == after[0])
            {
                before.RemoveAt(0);
                after.RemoveAt(0);
            }
            while (before.Count > 0 && after.Count > 0 && before[before.Count - 1] == after[after.Count - 1])
            {
                before.RemoveAt(before.Count - 1);
                after.RemoveAt(after.Count - 1);
            }
            return before.Select(line => "-" + line).Concat(after.Select(line => "+" + line)).ToArray();
        }

        [Test]
        public void ReportsSyntaxErrorsWithTheLocation()
        {
            var exception = Assert.Throws<KodamaBuildException>(() => Parse("<Kodama>\n  <Tree></Kodama>"));

            Assert.That(exception.Message, Does.StartWith("t.xml:2:9: "));
        }

        [Test]
        public void ChangesOnlyTheChangedPartOfAValue()
        {
            Assert.That(Diff(document => document.SetAttribute(Find(document, "While"), "if", "hp < 25 && near")),
                Is.EqualTo(new[] { "-      <While if='hp &lt; 10 &amp;&amp; near'>", "+      <While if='hp &lt; 25 &amp;&amp; near'>" }));
        }

        [TestCase("<A b=\"\"/>", "x < 1 && y == \"z\"", "<A b=\"x &lt; 1 &amp;&amp; y == &quot;z&quot;\"/>")]
        [TestCase("<A b=''/>", "it's \"ok\"", "<A b='it&apos;s \"ok\"'/>")]
        [TestCase("<A b='1'/>", "1", "<A b='1'/>")]
        [TestCase("<A b='&gt;&gt;'/>", ">", "<A b='&gt;'/>")]
        public void EscapesValues(string text, string value, string expected)
        {
            var document = Parse(text).SetAttribute(Parse(text).Root, "b", value);

            Assert.That(document.Text, Is.EqualTo(expected));
            Assert.That(document.Root.GetAttribute("b").Value, Is.EqualTo(value));
        }

        [TestCase("<A/>", "<A x=\"1\"/>")]
        [TestCase("<A />", "<A x=\"1\" />")]
        [TestCase("<A b='2'></A>", "<A b='2' x='1'></A>")]
        [TestCase("<A\n  b=\"2\"\n  c=\"3\"/>", "<A\n  b=\"2\"\n  c=\"3\"\n  x=\"1\"/>")]
        public void AddsAttributesInTheSameStyle(string text, string expected)
        {
            Assert.That(Edit(text, document => document.SetAttribute(document.Root, "x", "1")), Is.EqualTo(expected));
        }

        [TestCase("<A b='1' c='2'/>", "b", "<A c='2'/>")]
        [TestCase("<A b='1' c='2' />", "c", "<A b='1' />")]
        [TestCase("<A b='1'/>", "c", "<A b='1'/>")]
        [TestCase("<A\n  b='1'\n  c='2'/>", "c", "<A\n  b='1'/>")]
        public void RemovesAttributes(string text, string name, string expected)
        {
            Assert.That(Edit(text, document => document.RemoveAttribute(document.Root, name)), Is.EqualTo(expected));
        }

        [TestCase("<Switch2 a='1'/>", "<Switch10 a='1'/>")]
        [TestCase("<Switch2 a='1'><B/></Switch2 >", "<Switch10 a='1'><B/></Switch10 >")]
        public void RenamesBothTags(string text, string expected)
        {
            Assert.That(Edit(text, document => document.Rename(document.Root, "Switch10")), Is.EqualTo(expected));
        }

        [Test]
        public void InsertsBetweenSiblings()
        {
            Assert.That(Diff(document => document.Insert(Find(document, "Sequence"), 1, "<Repeat>\n  <Jump/>\n</Repeat>")),
                Is.EqualTo(new[] { "+        <Repeat>", "+          <Jump/>", "+        </Repeat>" }));
        }

        [Test]
        public void InsertsBeforeTheCommentOfTheNextSibling()
        {
            Assert.That(Diff(document => document.Insert(Find(document, "Fallback"), 0, "<Jump/>")), Is.EqualTo(new[] { "+      <Jump/>" }));
            Assert.That(Edit(Sample, document => document.Insert(Find(document, "Fallback"), 0, "<Jump/>")), Does.Contain("<Jump/>\n      <!-- flee"));
        }

        [Test]
        public void InsertsAfterTheCommentAtTheEndOfTheLine()
        {
            Assert.That(Edit(Sample, document => document.Insert(Find(document, "While"), 1, "<Jump/>")),
                Does.Contain("        <Flee/> <!-- run -->\n        <Jump/>\n      </While>"));
        }

        [TestCase("<A/>", "<A>\n  <B/>\n</A>")]
        [TestCase("<A b='1' />", "<A b='1'>\n  <B/>\n</A>")]
        [TestCase("<A></A>", "<A>\n  <B/>\n</A>")]
        [TestCase("<A>\n</A>", "<A>\n  <B/>\n</A>")]
        [TestCase("<A>\n  <!-- c -->\n</A>", "<A>\n  <!-- c -->\n  <B/>\n</A>")]
        [TestCase("<A> <!-- c --> </A>", "<A> <!-- c -->\n  <B/>\n</A>")]
        [TestCase("<A><C/></A>", "<A><B/><C/></A>")]
        [TestCase("<A> <C/> </A>", "<A> <B/> <C/> </A>")]
        public void InsertsTheFirstChild(string text, string expected)
        {
            Assert.That(Edit(text, document => document.Insert(document.Root, 0, "<B/>")), Is.EqualTo(expected));
        }

        [Test]
        public void FollowsTheIndentAndNewLinesOfTheFile()
        {
            var document = XmlTextDocument.Parse("<A>\r\n\t<B>\r\n\t\t<C/>\r\n\t</B>\r\n\t<D/>\r\n</A>\r\n", "t.xml");

            Assert.That(document.Insert(document.Root.Children[1], 0, "<E>\n  <F/>\n</E>").Text,
                Is.EqualTo("<A>\r\n\t<B>\r\n\t\t<C/>\r\n\t</B>\r\n\t<D>\r\n\t\t<E>\r\n\t\t  <F/>\r\n\t\t</E>\r\n\t</D>\r\n</A>\r\n"));
        }

        [Test]
        public void RemovesTheAttachedComments()
        {
            Assert.That(Diff(document => document.Remove(Find(document, "While"))), Is.EqualTo(new[]
            {
                "-      <!-- flee",
                "-           when weak -->",
                "-      <While if='hp &lt; 10 &amp;&amp; near'>",
                "-        <Flee/> <!-- run -->",
                "-      </While>",
            }));
            Assert.That(Diff(document => document.Remove(Find(document, "Flee"))), Is.EqualTo(new[] { "-        <Flee/> <!-- run -->" }));
        }

        [Test]
        public void KeepsCommentsSeparatedByABlankLine()
        {
            Assert.That(Edit(Sample, document => document.Remove(Find(document, "Sequence"))), Does.Contain("<!-- section -->"));
        }

        [TestCase("<A> <!-- a -->\n  <B/>\n</A>", "<A> <!-- a -->\n</A>")]
        [TestCase("<A><B/><C/></A>", "<A><C/></A>")]
        [TestCase("<A><B/> <C/></A>", "<A><C/></A>")]
        [TestCase("<A>\n  <B/> <C/>\n</A>", "<A>\n  <C/>\n</A>")]
        [TestCase("<A><C/> <B/></A>", "<A><C/></A>")]
        [TestCase("<A><?p?><B/></A>", "<A><?p?></A>")]
        [TestCase("<A>\n  <C/>\n\n  <B/>\n\n  <D/>\n</A>", "<A>\n  <C/>\n\n  <D/>\n</A>")]
        [TestCase("<A>\n  <C/>\n\n  <B/>\n  <D/>\n</A>", "<A>\n  <C/>\n\n  <D/>\n</A>")]
        public void RemovesWithoutLeavingSpaces(string text, string expected)
        {
            Assert.That(Edit(text, document => document.Remove(Find(document, "B"))), Is.EqualTo(expected));
        }

        [Test]
        public void MovesWithCommentsAndIndent()
        {
            Assert.That(Edit(Sample, document => document.Move(Find(document, "While"), Find(document, "Sequence"), 1)), Does.Contain(
                "          speed=\"2\"/>\n" +
                "        <!-- flee\n" +
                "             when weak -->\n" +
                "        <While if='hp &lt; 10 &amp;&amp; near'>\n" +
                "          <Flee/> <!-- run -->\n" +
                "        </While>\n" +
                "        <Wait/>\n"));
        }

        [Test]
        public void MovingBackRestoresTheText()
        {
            var document = Parse(Sample);
            var moved = document.Move(Find(document, "While"), Find(document, "Sequence"), 1);

            Assert.That(moved.Move(Find(moved, "While"), Find(moved, "Fallback"), 0).Text, Is.EqualTo(document.Text));
        }

        [Test]
        public void DoesNotReindentNewLinesInValues()
        {
            var document = Parse("<A>\n  <B>\n    <S code='x = 1;\n    y = 2'/>\n  </B>\n</A>");
            var moved = document.Move(Find(document, "S"), document.Root, 0);

            Assert.That(moved.Text, Is.EqualTo("<A>\n  <S code='x = 1;\n    y = 2'/>\n  <B>\n  </B>\n</A>"));
        }

        [Test]
        public void CannotMoveIntoItself()
        {
            var document = Parse(Sample);

            Assert.Throws<ArgumentException>(() => document.Move(Find(document, "While"), Find(document, "Flee"), 0));
            Assert.Throws<ArgumentException>(() => document.Move(Find(document, "While"), Find(document, "While"), 0));
        }

        // どの要素をどこへ動かしても、要素・属性・コメントは動かした所のほかは変わらない
        [Test]
        public void MovesAnyElementAnywhere()
        {
            var document = Parse(Sample);
            foreach (var element in All(document.Root).Skip(1))
            {
                foreach (var parent in All(document.Root).Except(All(element)))
                {
                    var count = parent.Children.Count(child => child != element);
                    for (var index = 0; index <= count; index++)
                    {
                        var moved = document.Move(element, parent, index);

                        var message = $"{element.Name} -> {parent.Name}[{index}]\n{moved.Text}";
                        Assert.That(Describe(moved.Root, null, null, 0), Is.EqualTo(Describe(document.Root, element, parent, index)), message);
                        Assert.That(GetComments(moved), Is.EquivalentTo(GetComments(document)), message);
                    }
                }
            }
        }

        // moved を parent の index 番目に動かしたとしたときの構造
        static string Describe(XmlTextElement element, XmlTextElement moved, XmlTextElement parent, int index)
        {
            var children = element.Children.Where(child => child != moved).ToList();
            if (element == parent) children.Insert(index, moved);
            var attributes = string.Join(",", element.Attributes.Select(attribute => attribute.Name + "=" + attribute.Value));
            return $"{element.Name}[{attributes}]({string.Join(" ", children.Select(child => Describe(child, moved, parent, index)))})";
        }

        static string[] GetComments(XmlTextDocument document)
            => Regex.Matches(document.Text, "<!--.*?-->", RegexOptions.Singleline).Cast<Match>().Select(match => Regex.Replace(match.Value, @"\s+", " ")).ToArray();
    }
}
