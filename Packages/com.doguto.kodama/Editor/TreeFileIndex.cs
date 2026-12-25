using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Kodama.Editor
{
    // プロジェクトのどのファイルに、どの id のツリーがあるか
    internal static class TreeFileIndex
    {
        // 値は索引の中身. 変わると、ほかのファイルを呼ぶ定義ファイルが読み込み直される
        const string Dependency = "Kodama/TreeFiles";

        // context のファイルから SubTree をたどって届く、ほかの定義ファイルをすべて返す.
        // アセットへの参照にすると、読み込む順番に左右され、互いに呼び合うファイルを扱えないので、中身を写す
        public static KodamaTreeFile[] CollectCalledFiles(AssetImportContext context, string text)
        {
            var called = new List<KodamaTreeFile>();
            if (!TryParse(context.assetPath, text, out var document)) return called.ToArray();

            var ids = new List<string>();
            AddSubTreeIds(document, ids);
            if (ids.Count == 0) return called.ToArray();

            context.DependsOnCustomDependency(Dependency);
            var pathsByTreeId = GetPathsByTreeId();
            var paths = new HashSet<string> { context.assetPath };
            for (var i = 0; i < ids.Count; i++)
            {
                if (!pathsByTreeId.TryGetValue(ids[i], out var path) || !paths.Add(path)) continue;

                context.DependsOnSourceAsset(path);
                var file = new KodamaTreeFile { Path = path, Text = File.ReadAllText(path) };
                called.Add(file);
                if (TryParse(path, file.Text, out var calledDocument)) AddSubTreeIds(calledDocument, ids);
            }
            return called.ToArray();
        }

        // 索引が前から変わっていれば、影響のある定義ファイルを読み込み直す
        public static void Update()
        {
            var text = new StringBuilder();
            foreach (var pair in GetPathsByTreeId())
            {
                text.Append(pair.Key).Append('\n').Append(pair.Value).Append('\n');
            }

            var hash = Hash128.Compute(text.ToString());
            if (SessionState.GetString(Dependency, "") == hash.ToString()) return;
            SessionState.SetString(Dependency, hash.ToString());
            AssetDatabase.RegisterCustomDependency(Dependency, hash);
            AssetDatabase.Refresh();
        }

        // id のツリーがあるファイル. 無ければ null
        public static string FindPath(string id) => GetPathsByTreeId().TryGetValue(id, out var path) ? path : null;

        // すべてのツリーの id
        public static IEnumerable<string> GetTreeIds() => GetPathsByTreeId().Keys;

        // 読み込みの途中でも使えるよう、アセットではなくファイルから読む. 重複した id は、パスの順で最初のもの
        static SortedDictionary<string, string> GetPathsByTreeId()
        {
            var paths = Array.FindAll(AssetDatabase.GetAllAssetPaths(), IsTreeFile);
            Array.Sort(paths, StringComparer.Ordinal);

            var pathsByTreeId = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                if (!TryParse(path, File.ReadAllText(path), out var document)) continue;
                foreach (var element in document.Children)
                {
                    var id = element.GetAttributeValue("id");
                    if (element.Name == "Tree" && id != null) pathsByTreeId.TryAdd(id, path);
                }
            }
            return pathsByTreeId;
        }

        static bool IsTreeFile(string path)
        {
            if (!path.EndsWith(".xml", StringComparison.Ordinal) || !File.Exists(path)) return false;
            return path.EndsWith(".kodama.xml", StringComparison.Ordinal) || AssetDatabase.GetImporterOverride(path) == typeof(KodamaTreeImporter);
        }

        // 誤りは KodamaTreePostprocessor が報告する
        static bool TryParse(string path, string text, out XmlElement document)
        {
            try
            {
                document = XmlParser.Parse(text, path);
                return true;
            }
            catch (KodamaBuildException)
            {
                document = null;
                return false;
            }
        }

        static void AddSubTreeIds(XmlElement element, List<string> ids)
        {
            var id = element.GetAttributeValue("id");
            if (element.Name == "SubTree" && id != null) ids.Add(id);
            foreach (var child in element.Children)
            {
                AddSubTreeIds(child, ids);
            }
        }
    }
}
