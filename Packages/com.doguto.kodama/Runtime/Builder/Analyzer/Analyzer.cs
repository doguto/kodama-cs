using System.Collections.Generic;
using System.Linq;

namespace Kodama
{
    // <Kodama> を解析し、ツリーを意味的に正しい IR にする. 定義ファイルの誤りはここで出し切る
    internal sealed class Analyzer
    {
        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用で、未登録の種別は子の数で決める
        readonly bool strict;

        public Analyzer(bool strict)
        {
            this.strict = strict;
        }

        // documents は定義ファイルごとの <Kodama>. ツリーの id はファイルをまたいで一意. 入口以外のツリーも検査する
        public IrTree Analyze(IReadOnlyList<XmlElement> documents, string entryTreeId)
        {
            if (string.IsNullOrEmpty(entryTreeId)) throw new KodamaBuildException("the id of the entry tree is required");

            var trees = AnalyzeTrees(documents);
            if (!trees.TryGetValue(entryTreeId, out var tree)) throw new KodamaBuildException($"unknown tree '{entryTreeId}'");

            // 入口のツリーは根なので、根のキー "@key" は自身のキー "key" になる
            var keys = new Dictionary<string, IrKey>();
            foreach (var pair in tree.Keys)
            {
                if (!KeyNotation.IsRootKey(pair.Key)) keys.Add(pair.Key, pair.Value);
            }
            foreach (var pair in tree.Keys)
            {
                if (KeyNotation.IsRootKey(pair.Key)) AnalyzerContext.AddKey(keys, KeyNotation.StripRootMark(pair.Key), pair.Value);
            }
            var root = new NodeRemapper(key => "{" + KeyNotation.StripRootMark(key) + "}", tree.Signature, "", null).Remap(tree.Root);
            return new IrTree(root, tree.Variables, tree.Signature, keys);
        }

        // 入口を決めず、すべてのツリーを検査だけする
        public void Check(IReadOnlyList<XmlElement> documents) => AnalyzeTrees(documents);

        Dictionary<string, IrTree> AnalyzeTrees(IReadOnlyList<XmlElement> documents)
        {
            var globalContext = new GlobalAnalyzerContext(strict);
            var definitions = globalContext.Definitions;
            foreach (var document in documents)
            {
                if (document.Name != "Kodama") throw new KodamaBuildException(document.Location, "root element must be <Kodama>");
                foreach (var attribute in document.Attributes)
                {
                    // エディターに XML スキーマの場所を伝える属性
                    if (attribute.Name == "xmlns:xsi" || attribute.Name == "xsi:noNamespaceSchemaLocation") continue;
                    throw new KodamaBuildException(document.Location, $"<Kodama> has no attribute '{attribute.Name}'");
                }

                foreach (var element in document.Children)
                {
                    if (element.Name == "Variable") throw new KodamaBuildException(element.Location, "<Variable> must be inside <Tree>");
                    if (element.Name != "Tree") throw new KodamaBuildException(element.Location, $"expected <Tree>, got <{element.Name}>");

                    var id = element.GetAttributeValue("id");
                    if (string.IsNullOrEmpty(id)) throw new KodamaBuildException(element.Location, "<Tree> requires 'id'");
                    foreach (var attribute in element.Attributes)
                    {
                        if (attribute.Name != "id") throw new KodamaBuildException(element.Location, $"<Tree> has no attribute '{attribute.Name}'");
                    }

                    if (definitions.TryGetValue(id, out var defined)) throw new KodamaBuildException(element.Location, $"duplicate tree '{id}', already defined in {defined.Location}");
                    definitions.Add(id, element);
                }

                if (document.Children.Count == 0) throw new KodamaBuildException(document.Location, "no <Tree> defined");
            }

            // 渡し忘れたファイルを 1 回で直せるよう、足りないツリーは 1 行ずつすべて並べる
            var missingTrees = new Dictionary<string, Location>();
            foreach (var definition in definitions.Values)
            {
                CollectMissingTrees(definition, definitions, missingTrees);
            }
            if (missingTrees.Count > 0)
            {
                var first = missingTrees.First();
                var others = missingTrees.Skip(1).Select(pair => $"\n{pair.Value}: unknown tree '{pair.Key}'");
                throw new KodamaBuildException(first.Value, $"unknown tree '{first.Key}'" + string.Concat(others));
            }

            // 入口から呼ばれないツリーの誤りも出すため、すべて解析する
            foreach (var document in documents)
            {
                foreach (var element in document.Children)
                {
                    TreeAnalyzer.Analyze(element.GetAttributeValue("id"), element, globalContext);
                }
            }
            return globalContext.Trees;
        }

        // missingTrees の値は、最初に呼んでいる <SubTree> の位置
        static void CollectMissingTrees(XmlElement element, Dictionary<string, XmlElement> definitions, Dictionary<string, Location> missingTrees)
        {
            foreach (var child in element.Children)
            {
                CollectMissingTrees(child, definitions, missingTrees);
            }
            if (element.Name != "SubTree") return;
            var id = element.GetAttributeValue("id");
            if (id != null && !definitions.ContainsKey(id)) missingTrees.TryAdd(id, element.Location);
        }
    }
}
