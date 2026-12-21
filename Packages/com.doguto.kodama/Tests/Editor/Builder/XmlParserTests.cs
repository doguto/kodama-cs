using NUnit.Framework;

namespace Kodama.Tests
{
    public class XmlParserTests
    {
        static XmlElement Parse(string text) => XmlParser.Parse(text, "t.xml");

        static string ErrorOf(string text) => Assert.Throws<KodamaBuildException>(() => Parse(text)).Message;

        [Test]
        public void ReadsElementsAndAttributesInOrder()
        {
            var root = Parse("<Kodama><Tree id='A'><Sequence><S a=\"1\" b='2'/><S/></Sequence></Tree></Kodama>");

            var sequence = root.Children[0].Children[0];
            Assert.That(root.Name, Is.EqualTo("Kodama"));
            Assert.That(root.Children[0].GetAttributeValue("id"), Is.EqualTo("A"));
            Assert.That(sequence.Children.Count, Is.EqualTo(2));
            Assert.That(sequence.Children[0].Attributes.ConvertAll(attribute => attribute.Name), Is.EqualTo(new[] { "a", "b" }));
            Assert.That(sequence.Children[0].GetAttributeValue("b"), Is.EqualTo("2"));
            Assert.That(sequence.Children[0].GetAttributeValue("c"), Is.Null);
        }

        [Test]
        public void ReadsNamesWithDigitsAndPunctuation()
        {
            var root = Parse("<a:b-c.d_1 x.y-z='1'/>");

            Assert.That(root.Name, Is.EqualTo("a:b-c.d_1"));
            Assert.That(root.GetAttributeValue("x.y-z"), Is.EqualTo("1"));
        }

        [Test]
        public void DecodesEntities()
        {
            var root = Parse("<S code='a &lt; b &amp;&amp; c &gt; d' q=\"&quot;&apos;\"/>");

            Assert.That(root.GetAttributeValue("code"), Is.EqualTo("a < b && c > d"));
            Assert.That(root.GetAttributeValue("q"), Is.EqualTo("\"'"));
        }

        [Test]
        public void AllowsTheOtherQuoteInsideAValue()
        {
            var root = Parse("<S a='say \"hi\"' b=\"it's\"/>");

            Assert.That(root.GetAttributeValue("a"), Is.EqualTo("say \"hi\""));
            Assert.That(root.GetAttributeValue("b"), Is.EqualTo("it's"));
        }

        [Test]
        public void SkipsCommentsDeclarationsAndWhitespace()
        {
            var root = Parse(
                "<?xml version='1.0'?>\n<!DOCTYPE kodama>\n<!-- head -->\n" +
                "<Kodama>\n  <!-- <Ignored/> -->\n  <Tree id = 'A' >\r\n\t<S/>\n  </Tree >\n</Kodama>\n<!-- tail -->\n");

            Assert.That(root.Children.Count, Is.EqualTo(1));
            Assert.That(root.Children[0].GetAttributeValue("id"), Is.EqualTo("A"));
            Assert.That(root.Children[0].Children[0].Name, Is.EqualTo("S"));
        }

        // 位置は '<' の行・列. 列は文字単位で 1 から
        [Test]
        public void ElementLocationPointsAtItsOpeningBracket()
        {
            var root = Parse("<Kodama>\n  <Tree id='A'>\n    <S/></Tree></Kodama>");

            var tree = root.Children[0];
            Assert.That(root.Location.ToString(), Is.EqualTo("t.xml:1:1"));
            Assert.That(tree.Location.ToString(), Is.EqualTo("t.xml:2:3"));
            Assert.That(tree.Children[0].Location.ToString(), Is.EqualTo("t.xml:3:5"));
        }

        // 実体参照は '&' の位置. 値が改行をまたいでも元の行・列
        [Test]
        public void ValuePositionsPointBackToTheSource()
        {
            var root = Parse("<If if='a &amp;&amp;\n b'/>");

            var positions = root.GetValuePositions("if");
            Assert.That(root.GetAttributeValue("if"), Is.EqualTo("a &&\n b"));
            Assert.That(positions.Length, Is.EqualTo(7));
            Assert.That(positions[0].ToString(), Is.EqualTo("t.xml:1:9"));
            Assert.That(positions[2].ToString(), Is.EqualTo("t.xml:1:11"));
            Assert.That(positions[3].ToString(), Is.EqualTo("t.xml:1:16"));
            Assert.That(positions[4].ToString(), Is.EqualTo("t.xml:1:21"));
            Assert.That(positions[6].ToString(), Is.EqualTo("t.xml:2:2"));
            Assert.That(root.GetValuePositions("else"), Is.Null);
        }

        [Test]
        public void ErrorCarriesItsLocation()
        {
            var exception = Assert.Throws<KodamaBuildException>(() => Parse("<Kodama>\n  <S a=1/>\n</Kodama>"));

            Assert.That(exception.Message, Is.EqualTo("t.xml:2:8: expected quoted attribute value"));
            Assert.That(exception.Location?.Line, Is.EqualTo(2));
            Assert.That(exception.Location?.Column, Is.EqualTo(8));
        }

        [TestCase("", "t.xml:1:1: empty document")]
        [TestCase("  <!-- only -->\n", "t.xml:2:1: empty document")]
        [TestCase("<A/><B/>", "t.xml:1:5: unexpected content after root element")]
        [TestCase("hello", "t.xml:1:1: expected '<'")]
        [TestCase("< A/>", "t.xml:1:2: expected a name")]
        [TestCase("<A b/>", "t.xml:1:5: expected '=' after attribute 'b'")]
        [TestCase("<A b='日本' c/>", "t.xml:1:12: expected '=' after attribute 'c'")]
        [TestCase("<A b='<'/>", "t.xml:1:7: '<' in attribute value")]
        [TestCase("<A b='1", "t.xml:1:8: unterminated attribute value")]
        [TestCase("<A b='&nbsp;'/>", "t.xml:1:7: unknown entity")]
        [TestCase("<A b='&#60;'/>", "t.xml:1:7: unknown entity")]
        [TestCase("<A b='1'\n   b='2'/>", "t.xml:2:4: duplicate attribute 'b'")]
        [TestCase("<Kodama><Tree id=\"A\"><S/></Tree>", "t.xml:1:33: unclosed element <Kodama>")]
        [TestCase("<Kodama><Tree id=\"A\">\n  <Sequence>\n</Tree></Kodama>", "t.xml:3:1: mismatched closing tag </Tree>, expected </Sequence>")]
        [TestCase("<A></A x>", "t.xml:1:8: expected '>'")]
        [TestCase("<Kodama><Tree id=\"A\">hello<S/></Tree></Kodama>", "t.xml:1:22: unexpected text")]
        [TestCase("<A><!-- open</A>", "t.xml:1:17: unterminated comment")]
        [TestCase("<?xml version='1.0'", "t.xml:1:20: unterminated processing instruction")]
        [TestCase("<!DOCTYPE", "t.xml:1:10: unterminated declaration")]
        public void ReportsSyntaxErrorsWithTheirPosition(string text, string expected)
        {
            Assert.That(ErrorOf(text), Is.EqualTo(expected));
        }
    }
}
