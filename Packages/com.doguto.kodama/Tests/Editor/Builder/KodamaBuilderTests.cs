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
        public void ReportsErrorsWithThePathOfTheAsset()
        {
            var asset = CreateAsset("Assets/Enemy.kodama.xml", "<Tree id='A'><NoSuchNode/></Tree>");
            var exception = Assert.Throws<KodamaBuildException>(() => KodamaBuilder.Build(asset, "A"));
            Assert.That(exception.Message, Does.StartWith("Assets/Enemy.kodama.xml:1:"));
        }

        [Test]
        public void ReportsUnknownEntryTrees()
        {
            var asset = CreateAsset("a.xml", "<Tree id='A'><AlwaysSuccess/></Tree>");
            Assert.That(() => KodamaBuilder.Build(asset, "Missing"), Throws.TypeOf<KodamaBuildException>().With.Message.Contains("unknown tree 'Missing'"));
        }
    }
}
