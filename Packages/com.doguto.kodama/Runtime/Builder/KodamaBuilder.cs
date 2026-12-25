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

            var sources = new List<KodamaSource> { new KodamaSource(asset.Path, asset.Text) };
            foreach (var file in asset.CalledFiles)
            {
                sources.Add(new KodamaSource(file.Path, file.Text));
            }

            template = Build(sources, treeId);
            asset.Templates.Add(treeId, template);
            return template;
        }

        // 自分でロードした XML から作る. SubTree で呼ぶツリーの定義ファイルも、すべて渡す.
        // 呼ぶたびに作り直すので、使い回すなら呼ぶ側が Template を持っておく
        public static TreeTemplate Build(IReadOnlyList<KodamaSource> sources, string treeId)
        {
            if (sources == null) throw new ArgumentNullException(nameof(sources));
            if (treeId == null) throw new ArgumentNullException(nameof(treeId));

            var documents = new List<XmlElement>();
            foreach (var source in sources)
            {
                documents.Add(XmlParser.Parse(source.Text, source.Name));
            }

            var tree = new Analyzer(true).Analyze(documents, treeId);
            Optimizer.Optimize(tree);
            return Generator.Generate(tree);
        }
    }
}
