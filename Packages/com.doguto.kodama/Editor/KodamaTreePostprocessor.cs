using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kodama.Editor
{
    // 定義ファイルが変わったら検査して誤りを Console に出し、Play 中なら KodamaRunner のツリーを作り直す.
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

            var errorCount = TreeFileChecker.CheckProject(checksAll ? null : changedPaths);

            // 変わったファイルを使うツリーを作り直させる
            bool IsChanged(KodamaTreeAsset asset) => checksAll || KodamaBuilder.CollectAssets(asset).Exists(used => changedPaths.Contains(used.Path));
            foreach (var asset in Resources.FindObjectsOfTypeAll<KodamaTreeAsset>())
            {
                if (IsChanged(asset)) asset.Templates.Clear();
            }

            // 誤りがあれば、実行中の個体は前のツリーのまま動かす
            if (errorCount > 0) return;
            foreach (var runner in UnityEngine.Object.FindObjectsByType<KodamaRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (runner.Tree == null || !IsChanged(runner.Asset)) continue;
                try
                {
                    runner.Reload();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, runner);
                }
            }
        }

        static bool IsTree(string path) => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(KodamaTreeAsset);
    }
}
