using System.IO;
using System.Text.RegularExpressions;
using Kodama.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kodama.Tests
{
    public class KodamaTreeImporterTests
    {
        const string Folder = "Assets/KodamaTreeImporterTests";

        [SetUp]
        public void CreateFolder() => Directory.CreateDirectory(Folder);

        [TearDown]
        public void DeleteFolder() => AssetDatabase.DeleteAsset(Folder);

        static string Import(string fileName, string text)
        {
            var path = Folder + "/" + fileName;
            File.WriteAllText(path, text);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return path;
        }

        [Test]
        public void ImportsKodamaXml()
        {
            const string text = "<Kodama><Tree id='A'><AlwaysSuccess/></Tree></Kodama>";
            var path = Import("Enemy.kodama.xml", text);

            var asset = AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path);
            Assert.That(asset.Path, Is.EqualTo(path));
            Assert.That(asset.Text, Is.EqualTo(text));
        }

        [Test]
        public void LeavesOtherXmlToUnity()
        {
            var path = Import("Settings.xml", "<Settings/>");
            Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>(path), Is.Not.Null);
        }

        [Test]
        public void ImportsOtherXmlWhenSelected()
        {
            var path = Import("Enemy.xml", "<Kodama><Tree id='A'><AlwaysSuccess/></Tree></Kodama>");
            AssetDatabase.SetImporterOverride<KodamaTreeImporter>(path);
            Assert.That(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path), Is.Not.Null);
        }

        [Test]
        public void ChecksTheTreeAfterImport()
        {
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(Folder + "/Unknown.kodama.xml:2:") + ".*unknown node type"));
            Import("Unknown.kodama.xml", "<Kodama>\n<Tree id='A'><NoSuchNode/></Tree></Kodama>");
        }

        [Test]
        public void ReportsErrorsWithTheirLocationAndKeepsTheAsset()
        {
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(Folder + "/Broken.kodama.xml:2:")));
            var path = Import("Broken.kodama.xml", "<Kodama>\n<Tree id=></Tree></Kodama>");
            Assert.That(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path), Is.Not.Null);
        }

        // 前に作った Template を使い回さない
        [Test]
        public void BuildsFromTheNewTextAfterReimport()
        {
            var path = Import("Enemy.kodama.xml", "<Kodama><Tree id='A'><AlwaysSuccess/></Tree></Kodama>");
            var asset = AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path);
            Assert.That(KodamaBuilder.Build(asset, "A").Instantiate(new Blackboard(), new InjectTable()).Tick(), Is.EqualTo(Status.Success));

            Import("Enemy.kodama.xml", "<Kodama><Tree id='A'><AlwaysFailure/></Tree></Kodama>");
            Assert.That(KodamaBuilder.Build(asset, "A").Instantiate(new Blackboard(), new InjectTable()).Tick(), Is.EqualTo(Status.Failure));
        }

        // 誤りは、読み込んだときとビルドの前に 1 回ずつ出る
        [Test]
        public void StopsTheBuildWhenATreeIsBroken()
        {
            var error = new Regex(Regex.Escape(Folder + "/Broken.kodama.xml:2:"));
            LogAssert.Expect(LogType.Error, error);
            LogAssert.Expect(LogType.Error, error);
            Import("Broken.kodama.xml", "<Kodama>\n<Tree id=></Tree></Kodama>");
            Assert.Throws<BuildFailedException>(() => new KodamaBuildPreprocessor().OnPreprocessBuild(null));
        }
    }
}
