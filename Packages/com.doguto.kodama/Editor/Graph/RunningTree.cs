using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Kodama.Editor
{
    // 動いている個体 1 つ. ノードの位置から、定義ファイルのどの要素かを引く.
    // SubTree は呼ぶたびに展開されるので、同じ要素のノードが、呼び出しごとに 1 つずつある
    internal sealed class RunningTree
    {
        public readonly Tree Tree;

        // 入口のツリー. 定義ファイルから作っていなければ、Path は null
        public readonly string EntryPath;
        public readonly string EntryTreeId;

        readonly RunningNode root;

        // 作ったときの定義ファイル. あとから編集されても、ノードの位置はこれに合う
        readonly Dictionary<string, XmlTextDocument> documents = new Dictionary<string, XmlTextDocument>();
        readonly Dictionary<(string Call, XmlTextElement Element), RunningNode> nodes = new Dictionary<(string, XmlTextElement), RunningNode>();

        // 呼び出しごとの、呼び先のいちばん上のノード. 平らにされると、いくつかに分かれる
        readonly Dictionary<string, List<RunningNode>> calledRoots = new Dictionary<string, List<RunningNode>>();

        // getText は、パスからテキストを返す. 無ければ null
        public RunningTree(Tree tree, Func<string, string> getText)
        {
            Tree = tree;
            root = RunningNode.Create(tree);
            Add(root, new HashSet<string>(), getText);

            // 根が SubTree だけのツリーでは、根のノードは呼び先のもの
            var entry = root.Node.Location;
            while (entry.Caller != null) entry = entry.Caller.Location;
            var element = Find(entry, getText);
            while (element != null && element.Name != "Tree") element = element.Parent;
            if (element == null) return;
            EntryPath = entry.File;
            EntryTreeId = element.GetAttribute("id")?.Value;
        }

        public static string GetAssetText(string path)
        {
            var asset = path == null ? null : AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path);
            return asset == null ? null : asset.Text;
        }

        public void Refresh() => root.Refresh();

        // 呼び出しの列. 内側の <SubTree> から並べる. 入口のツリーなら空
        public static string GetCall(Location location) => location.Caller == null ? "" : AddCall(location.Caller.Location, GetCall(location.Caller.Location));

        static string AddCall(Location subTree, string call) => call == "" ? subTree.ToString() : subTree + "\n" + call;

        // id のツリーが、どの呼び出しで動いているか
        public List<string> GetCalls(string path, string id)
        {
            var tree = FindTree(path, id);
            return tree == null ? new List<string>() : nodes.Keys.Where(key => GraphEdit.IsInside(key.Element, tree)).Select(key => key.Call).Distinct().ToList();
        }

        // shown は、いま見せている <Tree>. その中のノードごとに、状態を表す実行時のノードを前順で返す. 最適化で消えたノードは空.
        // 作ったときからノードの並びが変わっていれば、対応が分からないので null
        public List<IReadOnlyList<RunningNode>> Match(string path, XmlTextElement shown, string call)
        {
            var tree = FindTree(path, shown.GetAttribute("id")?.Value);
            if (tree == null || !IsSameShape(tree, shown)) return null;
            return GetNodes(tree).ConvertAll<IReadOnlyList<RunningNode>>(element =>
            {
                if (nodes.TryGetValue((call, element), out var node)) return new[] { node };
                if (element.Name == "SubTree" && calledRoots.TryGetValue(AddCall(GetLocation(path, element), call), out var called)) return called;
                return Array.Empty<RunningNode>();
            });
        }

        // shown の中の index 番目のノードが SubTree のとき、その呼び先の呼び出しの列
        public string GetCallInto(string path, XmlTextElement shown, int index, string call)
        {
            var tree = FindTree(path, shown.GetAttribute("id")?.Value);
            if (tree == null || !IsSameShape(tree, shown)) return "";
            return AddCall(GetLocation(path, GetNodes(tree)[index]), call);
        }

        // <Variable> を除いた、中のノードを前順で
        public static List<XmlTextElement> GetNodes(XmlTextElement tree)
        {
            var elements = new List<XmlTextElement>();
            void Add(XmlTextElement element)
            {
                if (element.Name == "Variable") return;
                elements.Add(element);
                element.Children.ForEach(Add);
            }
            tree.Children.ForEach(Add);
            return elements;
        }

        Location GetLocation(string path, XmlTextElement element) => documents[path].GetLocation(element.Start, path);

        // parentCalls は、親が入っている呼び出し
        void Add(RunningNode node, HashSet<string> parentCalls, Func<string, string> getText)
        {
            var location = node.Node.Location;
            var element = Find(location, getText);

            // 最適化でまとめたノードは、先頭の子の位置を持つ. 名前が違うので除ける. SubTree の中のノードの名前には、前に "id/" が付いている
            var name = node.Node.Name;
            if (element != null && (name == element.Name || name.EndsWith("/" + element.Name, StringComparison.Ordinal)))
            {
                nodes.TryAdd((GetCall(location), element), node);

                var calls = new HashSet<string>();
                for (var current = location; current.Caller != null; current = current.Caller.Location)
                {
                    var call = GetCall(current);
                    calls.Add(call);
                    if (parentCalls.Contains(call)) continue;
                    if (!calledRoots.TryGetValue(call, out var called)) calledRoots.Add(call, called = new List<RunningNode>());
                    called.Add(node);
                }
                parentCalls = calls;
            }
            foreach (var child in node.Children)
            {
                Add(child, parentCalls, getText);
            }
        }

        XmlTextElement Find(Location location, Func<string, string> getText)
        {
            if (location.File == null) return null;
            if (!documents.TryGetValue(location.File, out var document))
            {
                var text = getText(location.File);
                document = text == null ? null : XmlTextDocument.Parse(text, location.File);
                documents.Add(location.File, document);
            }
            return document?.Find(location, out _);
        }

        XmlTextElement FindTree(string path, string id)
            => documents.TryGetValue(path, out var document) && document != null ? document.Root.Children.Find(tree => tree.GetAttribute("id")?.Value == id) : null;

        static bool IsSameShape(XmlTextElement tree, XmlTextElement shown)
        {
            var nodes = GetNodes(tree);
            var shownNodes = GetNodes(shown);
            if (nodes.Count != shownNodes.Count) return false;
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Name != shownNodes[i].Name || nodes[i].Children.Count != shownNodes[i].Children.Count) return false;
            }
            return true;
        }
    }
}
