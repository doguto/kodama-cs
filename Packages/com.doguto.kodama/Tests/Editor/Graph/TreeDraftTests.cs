using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kodama.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kodama.Tests
{
    public class TreeDraftTests
    {
        const string Path = "Assets/KodamaDraftTest.kodama.xml";
        const string Before = "<Kodama>\r\n  <Tree id='Draft'><AlwaysSuccess/></Tree>\r\n</Kodama>\r\n";
        const string After = "<Kodama>\r\n  <Tree id='Draft'><AlwaysFailure/></Tree>\r\n</Kodama>\r\n";

        TreeDraft draft;

        void Open(bool hasBom)
        {
            File.WriteAllText(Path, Before, new UTF8Encoding(hasBom));
            AssetDatabase.ImportAsset(Path);
            draft = TreeDraft.Create(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(Path));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(draft);
            AssetDatabase.DeleteAsset(Path);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SavesWithoutChangingTheEncoding(bool hasBom)
        {
            Open(hasBom);
            Assert.That(draft.IsFileChanged(), Is.False);

            draft.Edit(After, new List<DraftFragment>(), "Edit");
            Assert.That(draft.IsDirty, Is.True);
            draft.Save();

            Assert.That(draft.IsDirty, Is.False);
            Assert.That(draft.Asset.Text, Is.EqualTo(After));
            var encoding = new UTF8Encoding(hasBom);
            Assert.That(File.ReadAllBytes(Path), Is.EqualTo(encoding.GetPreamble().Concat(encoding.GetBytes(After))));
        }

        [Test]
        public void UndoRestoresTheText()
        {
            Open(false);
            draft.Edit(After, new List<DraftFragment>(), "Edit");
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();

            Assert.That(draft.Text, Is.EqualTo(Before));
            Assert.That(draft.IsDirty, Is.False);
        }

        [Test]
        public void FindsChangesMadeOutside()
        {
            Open(false);
            File.WriteAllText(Path, After);

            Assert.That(draft.IsFileChanged(), Is.True);
        }
    }
}
