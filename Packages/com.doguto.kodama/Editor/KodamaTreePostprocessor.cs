using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kodama.Editor
{
    // 定義ファイルが変わったら検査し、誤りを Console に出す.
    // 読み込みの途中ではほかの定義ファイルが揃っていないので、Importer ではなく、読み込みがすべて終わった後に行う
    internal sealed class KodamaTreePostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
        {
            var changedPaths = new HashSet<string>();
            foreach (var path in importedAssets)
            {
                if (IsTree(path)) changedPaths.Add(path);
            }
            foreach (var path in movedAssets)
            {
                if (IsTree(path)) changedPaths.Add(path);
            }

            // C# を変えるとノードやポートが変わり、ファイルを消すと呼ぶ側が壊れるので、すべて検査し直す
            var checksAll = didDomainReload || Array.Exists(deletedAssets, path => path.EndsWith(".xml", StringComparison.Ordinal));
            if (!checksAll && changedPaths.Count == 0) return;

            var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(KodamaTreeAsset)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                texts[path] = AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path).Text;
            }
            foreach (var error in TreeFileChecker.Check(texts, checksAll ? null : changedPaths))
            {
                var asset = error.Location.HasValue ? AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(error.Location.Value.File) : null;
                Debug.LogError(error.Message, asset);
            }
        }

        static bool IsTree(string path) => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(KodamaTreeAsset);
    }
}
