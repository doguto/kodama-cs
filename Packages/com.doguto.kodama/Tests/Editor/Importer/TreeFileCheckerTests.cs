using System;
using System.Collections.Generic;
using System.Linq;
using Kodama.Editor;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class TreeFileCheckerTests
    {
        const string Valid = "<AlwaysSuccess/>";

        // files は「ファイル名: ツリーの id: 中身」
        static string[] Check(string[] changedPaths, params string[] files)
        {
            var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                var parts = file.Split(new[] { ": " }, StringSplitOptions.None);
                texts.Add(parts[0], $"<Kodama>\n<Tree id='{parts[1]}'>{parts[2]}</Tree></Kodama>");
            }
            var changed = changedPaths == null ? null : new HashSet<string>(changedPaths);
            return TreeFileChecker.Check(texts, changed).Select(error => error.Message).ToArray();
        }

        [Test]
        public void ResolvesSubTreesInOtherFiles()
        {
            Assert.That(Check(null, "a.xml: A: <SubTree id='B'/>", "b.xml: B: <SubTree id='C'/>", "c.xml: C: " + Valid), Is.Empty);
        }

        [Test]
        public void ReportsErrorsOfEveryFile()
        {
            var errors = Check(null, "a.xml: A: <Unknown1/>", "b.xml: B: <SubTree id='Missing'/>", "c.xml: C: " + Valid);
            Assert.That(errors, Has.Length.EqualTo(2));
            Assert.That(errors[0], Does.StartWith("a.xml:2:").And.Contain("Unknown1"));
            Assert.That(errors[1], Does.StartWith("b.xml:2:").And.Contain("Missing"));
        }

        [Test]
        public void ReportsAnErrorOfASharedTreeOnce()
        {
            var errors = Check(null, "a.xml: A: <SubTree id='C'/>", "b.xml: B: <SubTree id='C'/>", "c.xml: C: <Unknown1/>");
            Assert.That(errors, Has.Length.EqualTo(1));
            Assert.That(errors[0], Does.StartWith("c.xml:2:"));
        }

        [Test]
        public void ReportsTreesDefinedInTwoFiles()
        {
            var errors = Check(null, "a.xml: A: " + Valid, "b.xml: A: " + Valid);
            Assert.That(errors, Has.Length.EqualTo(1));
            Assert.That(errors[0], Does.Contain("a.xml:2:").And.Contain("b.xml:2:").And.Contain("duplicate tree 'A'"));
        }

        [Test]
        public void ReportsRecursionAcrossFiles()
        {
            Assert.That(Check(null, "a.xml: A: <SubTree id='B'/>", "b.xml: B: <SubTree id='A'/>"), Has.All.Contain("recursive SubTree"));
        }

        // b.xml を変えたら、呼ぶ a.xml も検査する. 関係のない c.xml の誤りは出さない
        [Test]
        public void ChecksTheChangedFilesAndTheirCallers()
        {
            var errors = Check(new[] { "b.xml" }, "a.xml: A: <SubTree id='B' speed='1'/>", "b.xml: B: " + Valid, "c.xml: C: <Unknown1/>");
            Assert.That(errors, Has.Length.EqualTo(1));
            Assert.That(errors[0], Does.StartWith("a.xml:2:").And.Contain("speed"));
        }

        [Test]
        public void ReportsSyntaxErrorsOfTheChangedFiles()
        {
            var files = new[] { "a.xml: A: <", "b.xml: B: " + Valid };
            Assert.That(Check(null, files), Has.Length.EqualTo(1).And.All.StartsWith("a.xml:2:"));
            Assert.That(Check(new[] { "a.xml" }, files), Has.Length.EqualTo(1));
            Assert.That(Check(new[] { "b.xml" }, files), Is.Empty);
        }
    }
}
