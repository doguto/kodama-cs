using System;
using System.Collections.Generic;

namespace Kodama
{
    // 定義ファイルから TreeTemplate を作る
    public static class KodamaBuilder
    {
        // treeId は入口のツリーの id. 一度作った Template はアセットに残し、2 回目からはそれを返す
        public static TreeTemplate Build(KodamaTreeAsset asset, string treeId)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (treeId == null) throw new ArgumentNullException(nameof(treeId));
            if (asset.Templates.TryGetValue(treeId, out var template)) return template;

            // 入口から参照をたどり、必要な定義ファイルをすべて集める
            var assets = new List<KodamaTreeAsset> { asset };
            var documents = new List<XmlElement>();
            for (var i = 0; i < assets.Count; i++)
            {
                documents.Add(XmlParser.Parse(assets[i].Text, assets[i].Path));
                foreach (var reference in assets[i].References)
                {
                    if (!assets.Contains(reference)) assets.Add(reference);
                }
            }

            var tree = new Analyzer(true).Analyze(documents, treeId);
            Optimizer.Optimize(tree);
            template = Generator.Generate(tree);
            asset.Templates.Add(treeId, template);
            return template;
        }
    }
}
