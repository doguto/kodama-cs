using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Kodama.Editor
{
    // 編集中の定義ファイル. Undo はテキストを丸ごと戻す. ScriptableObject なのは、Undo とコンパイルをまたぐため
    internal sealed class TreeDraft : ScriptableObject
    {
        public KodamaTreeAsset Asset;
        public string Text;

        // 最後に読んだか保存した、ファイルの中身
        public string SavedText;

        public bool IsDirty => Text != SavedText;

        public static TreeDraft Create(KodamaTreeAsset asset)
        {
            var draft = CreateInstance<TreeDraft>();
            draft.hideFlags = HideFlags.HideAndDontSave;
            draft.Asset = asset;
            draft.Text = draft.SavedText = asset.Text;
            return draft;
        }

        public void Edit(string text, string name)
        {
            if (text == Text) return;
            Undo.IncrementCurrentGroup();
            Undo.RecordObject(this, name);
            Text = text;
        }

        // ファイルが、最後に読んだときから外で変わっているか
        public bool IsFileChanged() => ReadFile(out _) != SavedText;

        public void Save()
        {
            var path = AssetDatabase.GetAssetPath(Asset);
            ReadFile(out var encoding);
            AssetDatabase.MakeEditable(path);
            File.WriteAllText(path, Text, encoding);
            SavedText = Text;
            AssetDatabase.ImportAsset(path);
        }

        // encoding は、書き戻しても BOM の有無が変わらないもの
        string ReadFile(out Encoding encoding)
        {
            using var reader = new StreamReader(AssetDatabase.GetAssetPath(Asset), new UTF8Encoding(false), true);
            var text = reader.ReadToEnd();
            encoding = reader.CurrentEncoding;
            return text;
        }
    }
}
