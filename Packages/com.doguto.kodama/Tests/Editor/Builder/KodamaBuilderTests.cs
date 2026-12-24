using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class KodamaBuilderTests
    {
        static KodamaTreeAsset CreateAsset(string path, string trees)
        {
            var asset = ScriptableObject.CreateInstance<KodamaTreeAsset>();
            asset.Path = path;
            asset.Text = "<Kodama>" + trees + "</Kodama>";
            return asset;
        }

        static Status Run(TreeTemplate template) => template.Instantiate(new Blackboard(), new InjectTable()).Tick();

        [Test]
        public void BuildsTheTreeWithTheGivenId()
        {
            var asset = CreateAsset("a.xml", "<Tree id='A'><AlwaysSuccess/></Tree><Tree id='B'><AlwaysFailure/></Tree>");
            Assert.That(Run(KodamaBuilder.Build(asset, "A")), Is.EqualTo(Status.Success));
            Assert.That(Run(KodamaBuilder.Build(asset, "B")), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void ReturnsTheSameTemplate()
        {
            var asset = CreateAsset("a.xml", "<Tree id='A'><AlwaysSuccess/></Tree>");
            Assert.That(KodamaBuilder.Build(asset, "A"), Is.SameAs(KodamaBuilder.Build(asset, "A")));
        }

        // b.xml と c.xml は互いを呼ぶ
        [Test]
        public void CollectsReferencedAssets()
        {
            var a = CreateAsset("a.xml", "<Tree id='A'><SubTree id='B'/></Tree>");
            var b = CreateAsset("b.xml", "<Tree id='B'><SubTree id='C'/></Tree><Tree id='D'><AlwaysFailure/></Tree>");
            var c = CreateAsset("c.xml", "<Tree id='C'><SubTree id='D'/></Tree>");
            a.References = new[] { b };
            b.References = new[] { c };
            c.References = new[] { b };
            Assert.That(Run(KodamaBuilder.Build(a, "A")), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void BuildsFromSources()
        {
            var sources = new[]
            {
                new KodamaSource("enemy", "<Kodama><Tree id='A'><Inverter><SubTree id='B'/></Inverter></Tree></Kodama>"),
                new KodamaSource("common", "<Kodama><Tree id='B'><AlwaysSuccess/></Tree></Kodama>"),
            };
            Assert.That(Run(KodamaBuilder.Build(sources, "A")), Is.EqualTo(Status.Failure));
        }

        [Test]
        public void ReportsMissingSources()
        {
            var sources = new[] { new KodamaSource("enemy", "<Kodama><Tree id='A'><SubTree id='B'/></Tree></Kodama>") };
            var exception = Assert.Throws<KodamaBuildException>(() => KodamaBuilder.Build(sources, "A"));
            Assert.That(exception.Message, Does.StartWith("enemy:1:").And.EndWith("unknown tree 'B'"));
        }

        [Test]
        public void ReportsErrorsWithThePathOfTheAsset()
        {
            var asset = CreateAsset("Assets/Enemy.kodama.xml", "<Tree id='A'><NoSuchNode/></Tree>");
            var exception = Assert.Throws<KodamaBuildException>(() => KodamaBuilder.Build(asset, "A"));
            Assert.That(exception.Message, Does.StartWith("Assets/Enemy.kodama.xml:1:"));
        }

        // 入口から呼ばれないツリーや、参照先のファイルの分も含めて、1 回ですべて出す
        [Test]
        public void ReportsAllMissingTreesAtOnce()
        {
            var a = CreateAsset("a.xml", "\n<Tree id='A'><Sequence><SubTree id='B'/><SubTree id='X'/></Sequence></Tree>\n<Tree id='Unused'><SubTree id='Y'/></Tree>");
            var b = CreateAsset("b.xml", "\n<Tree id='B'><Fallback><SubTree id='X'/><SubTree id='Z'/></Fallback></Tree>");
            a.References = new[] { b };

            var lines = Assert.Throws<KodamaBuildException>(() => KodamaBuilder.Build(a, "A")).Message.Split('\n');
            Assert.That(lines, Has.Length.EqualTo(3));
            Assert.That(lines[0], Does.StartWith("a.xml:2:").And.EndWith("unknown tree 'X'"));
            Assert.That(lines[1], Does.StartWith("a.xml:3:").And.EndWith("unknown tree 'Y'"));
            Assert.That(lines[2], Does.StartWith("b.xml:2:").And.EndWith("unknown tree 'Z'"));
        }

        [Test]
        public void ReportsUnknownEntryTrees()
        {
            var asset = CreateAsset("a.xml", "<Tree id='A'><AlwaysSuccess/></Tree>");
            Assert.That(() => KodamaBuilder.Build(asset, "Missing"), Throws.TypeOf<KodamaBuildException>().With.Message.Contains("unknown tree 'Missing'"));
        }
    }
}
