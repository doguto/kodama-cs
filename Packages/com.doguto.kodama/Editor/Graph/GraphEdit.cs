using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kodama.Editor
{
    // グラフの操作 1 回分. ツリーと、つながっていない部分木のテキストを書き換える.
    // 引数の要素は、操作を始める前の Document か Fragments のもの. 操作をすると古くなるので、1 つにつき 1 回だけ操作する
    internal sealed class GraphEdit
    {
        const float DuplicateOffset = 40;

        public XmlTextDocument Document { get; private set; }
        public readonly List<GraphFragment> Fragments;

        readonly int treeIndex;

        public GraphEdit(XmlTextDocument document, XmlTextElement tree, IEnumerable<GraphFragment> fragments)
        {
            Document = document;
            treeIndex = document.Root.Children.IndexOf(tree);
            Fragments = new List<GraphFragment>(fragments);
        }

        XmlTextElement Tree => Document.Root.Children[treeIndex];

        bool HasRoot => Tree.Children.Exists(element => element.Name != "Variable");

        // 子を 1 つしか持てないか
        public static bool HasSingleChild(string name) => GraphNodeKinds.Get(name) == GraphNodeKind.Decorator;

        // value が null なら消す
        public void SetAttribute(XmlTextElement element, string name, string value) => SetAttribute(GetPath(element), name, value);

        // Switch の子の、case の値を変える
        public void SetCase(XmlTextElement child, string value) => SetAttribute(child.Parent, "case_" + (child.Parent.Children.IndexOf(child) + 1), value);

        // ツリーが空なら根にする
        public void Add(string text, Vector2 position)
        {
            if (HasRoot) Fragments.Add(new GraphFragment(text, position));
            else Put(text, GetPath(Tree), Tree.Children.Count, null);
        }

        public void Add(string text, XmlTextElement parent, int index, Vector2 detachedPosition)
        {
            var path = GetPath(parent);
            DetachOnlyChild(path, detachedPosition);
            Put(text, path, index, null);
        }

        // child を parent の下へ移す. index は、child を除いた兄弟の中の順番.
        // parent が子を 1 つしか持てなければ、前の子を切り離して detachedPosition に置く
        public void Connect(XmlTextElement child, XmlTextElement parent, int index, Vector2 detachedPosition)
        {
            if (IsInside(parent, child)) return;

            var wasRoot = child.Parent?.Name == "Tree";
            var isSameParent = child.Parent == parent;
            var target = GetPath(parent);
            var text = Take(GetPath(child), out var label, target);
            DetachOnlyChild(target, detachedPosition);
            Put(text, target, index, isSameParent ? label : null);

            // 根の上に足したノードを、新しい根にする
            if (!wasRoot || target.Fragment == null || HasRoot) return;
            Fragments.Remove(target.Fragment);
            Add(target.Fragment.Document.Text, default);
        }

        public void Detach(XmlTextElement child, Vector2 position) => Detach(GetPath(child), position);

        // child の場所に text のノードを置き、child をその下へ移す
        public void Wrap(XmlTextElement child, string text)
        {
            var path = GetPath(child);
            var fragment = path.IsRoot ? path.Fragment : null;
            var inner = Take(path, out var label);
            var wrapper = XmlTextDocument.Parse(text, "");
            text = wrapper.Insert(wrapper.Root, 0, inner).Text;
            if (fragment != null) Fragments.Add(new GraphFragment(text, fragment.Position));
            else Put(text, path.GetParent(), path.Index, label);
        }

        // 前の根は切り離して detachedPosition に置く
        public void SetRoot(XmlTextElement element, Vector2 detachedPosition)
        {
            var path = GetPath(element);
            if (element.Parent?.Name == "Tree") return;

            var text = Take(path, out _);
            for (var i = Tree.Children.Count - 1; i >= 0; i--)
            {
                if (Tree.Children[i].Name != "Variable") Detach(GetPath(Tree.Children[i]), detachedPosition);
            }
            Add(text, default);
        }

        // nodes を部分木ごと消し、cut を親から切り離す
        public void Delete(IEnumerable<XmlTextElement> nodes, IEnumerable<(XmlTextElement Element, Vector2 Position)> cut)
        {
            var deleted = GetTopmost(nodes);
            var detached = cut.Where(item => !deleted.Exists(node => IsInside(item.Element, node))).ToList();
            var deletedPaths = deleted.ConvertAll(GetPath);
            var detachedPaths = detached.ConvertAll(item => GetPath(item.Element));

            // 消す部分木の中から切り離すものはないので、消すほうを先にしてよい. 切り離すほうは、入れ子なら内側から
            for (var i = 0; i < deletedPaths.Count; i++)
            {
                Take(deletedPaths[i], out _, deletedPaths.Skip(i + 1).Concat(detachedPaths).ToArray());
            }
            var order = Enumerable.Range(0, detached.Count).OrderByDescending(i => detachedPaths[i].Indices.Count).ToArray();
            for (var i = 0; i < order.Length; i++)
            {
                Detach(detachedPaths[order[i]], detached[order[i]].Position, order.Skip(i + 1).Select(other => detachedPaths[other]).ToArray());
            }
        }

        // すぐ右に複製する. 親がもう子を持てなければ、つながっていない部分木にする. positions は nodes と同じ並び
        public void Duplicate(IReadOnlyList<XmlTextElement> nodes, IReadOnlyList<Vector2> positions)
        {
            var topmost = GetTopmost(nodes);
            var paths = topmost.ConvertAll(GetPath);
            for (var i = 0; i < topmost.Count; i++)
            {
                var path = paths[i];
                var text = GetDocument(path).GetFragment(Resolve(path));
                var parent = topmost[i].Parent;
                if (parent == null || parent.Name == "Tree" || HasSingleChild(parent.Name))
                {
                    var position = positions[nodes.ToList().IndexOf(topmost[i])];
                    Fragments.Add(new GraphFragment(text, position + new Vector2(DuplicateOffset, DuplicateOffset)));
                    continue;
                }
                Put(text, path.GetParent(), path.Index + 1, null, paths.Skip(i + 1).ToArray());
            }
        }

        // text は、並べて書いた要素. 要素として読めなければ false
        public static bool TryReadElements(string text, out List<string> elements)
        {
            elements = new List<string>();
            try
            {
                var document = XmlTextDocument.Parse("<Kodama>\n" + text + "\n</Kodama>", "");
                foreach (var element in document.Root.Children)
                {
                    if (element.Name == "Tree" || element.Name == "Kodama" || element.Name == "Variable") return false;
                    elements.Add(document.GetFragment(element));
                }
                return elements.Count != 0;
            }
            catch (KodamaBuildException)
            {
                return false;
            }
        }

        // 並べ替え. moved は同じ親の子とその新しい順番で、順番の小さいほうから並べる
        public void Reorder(IReadOnlyList<(XmlTextElement Element, int Index)> moved)
        {
            var paths = moved.Select(item => GetPath(item.Element)).ToList();
            var parent = paths[0].GetParent();
            var taken = new List<(string Text, string Label)>();
            for (var i = 0; i < moved.Count; i++)
            {
                var text = Take(paths[i], out var label, paths.Skip(i + 1).ToArray());
                taken.Add((text, label));
            }

            // Switch の default は最後に置くので、先に戻す
            var order = Enumerable.Range(0, moved.Count).OrderBy(i => taken[i].Label == null ? 0 : 1).ThenBy(i => moved[i].Index);
            foreach (var i in order)
            {
                Put(taken[i].Text, parent, moved[i].Index, taken[i].Label);
            }
        }

        public void AddVariable()
        {
            var names = Tree.Children.Where(element => element.Name == "Variable").Select(element => element.GetAttribute("name")?.Value).ToList();
            var name = "variable";
            for (var number = 2; names.Contains(name); number++)
            {
                name = "variable" + number;
            }
            Put($"<Variable name=\"{name}\" type=\"int\"/>", GetPath(Tree), names.Count, null);
        }

        public void RemoveVariable(XmlTextElement variable) => Take(GetPath(variable), out _);

        public static bool IsInside(XmlTextElement element, XmlTextElement ancestor)
        {
            for (; element != null; element = element.Parent)
            {
                if (element == ancestor) return true;
            }
            return false;
        }

        // ほかの nodes の中にあるものを除く
        public static List<XmlTextElement> GetTopmost(IEnumerable<XmlTextElement> nodes)
        {
            var set = new HashSet<XmlTextElement>(nodes);
            return set.Where(node => node.Parent == null || !set.Any(other => IsInside(node.Parent, other))).ToList();
        }

        GraphNodePath GetPath(XmlTextElement element)
        {
            var root = element;
            while (root.Parent != null) root = root.Parent;
            var fragment = root == Document.Root ? null : Fragments.Find(item => item.Document.Root == root);
            if (fragment == null && root != Document.Root) throw new ArgumentException("the element is not in this edit", nameof(element));
            return new GraphNodePath(fragment, element);
        }

        XmlTextDocument GetDocument(GraphNodePath path) => path.Fragment == null ? Document : path.Fragment.Document;

        void SetDocument(GraphNodePath path, XmlTextDocument document)
        {
            if (path.Fragment == null) Document = document;
            else path.Fragment.Document = document;
        }

        XmlTextElement Resolve(GraphNodePath path)
        {
            var element = GetDocument(path).Root;
            foreach (var index in path.Indices)
            {
                element = element.Children[index];
            }
            return element;
        }

        void SetAttribute(GraphNodePath path, string name, string value)
        {
            var document = GetDocument(path);
            var element = Resolve(path);
            SetDocument(path, value == null ? document.RemoveAttribute(element, name) : document.SetAttribute(element, name, value));
        }

        void DetachOnlyChild(GraphNodePath parent, Vector2 position)
        {
            var element = Resolve(parent);
            if (HasSingleChild(element.Name) && element.Children.Count != 0) Detach(new GraphNodePath(parent, 0), position);
        }

        void Detach(GraphNodePath path, Vector2 position, params GraphNodePath[] tracked)
        {
            if (path.IsRoot) return;
            Fragments.Add(new GraphFragment(Take(path, out _, tracked), position));
        }

        // 抜いて、テキストを返す. label は Switch の case の値で、default か、親が Switch でなければ null.
        // tracked は、抜いたあとも使う道順
        string Take(GraphNodePath path, out string label, params GraphNodePath[] tracked)
        {
            label = null;
            if (path.IsRoot)
            {
                Fragments.Remove(path.Fragment);
                return path.Fragment.Document.Text;
            }

            var parent = path.GetParent();
            if (SwitchAnalyzer.IsSwitch(Resolve(parent).Name))
            {
                var cases = GetCases(Resolve(parent));
                if (path.Index < cases.Count)
                {
                    label = cases[path.Index];
                    cases.RemoveAt(path.Index);
                    SetCases(parent, cases);
                }
            }

            var document = GetDocument(path);
            var element = Resolve(path);
            var text = document.GetFragment(element);
            SetDocument(path, document.Remove(element));
            foreach (var other in tracked)
            {
                other.OnRemoved(path);
            }
            return text;
        }

        void Put(string text, GraphNodePath parent, int index, string label, params GraphNodePath[] tracked)
        {
            var element = Resolve(parent);
            index = Math.Min(index, element.Children.Count);
            if (SwitchAnalyzer.IsSwitch(element.Name))
            {
                // default は最後のまま. まだ子の足りない case があれば、それを埋める
                var cases = GetCases(element);
                if (element.Children.Count > cases.Count)
                {
                    index = Math.Min(index, cases.Count);
                    cases.Insert(index, label ?? "");
                    SetCases(parent, cases);
                }
                else
                {
                    index = element.Children.Count;
                }
            }

            SetDocument(parent, GetDocument(parent).Insert(Resolve(parent), index, text));
            var inserted = new GraphNodePath(parent, index);
            foreach (var other in tracked)
            {
                other.OnInserted(inserted);
            }
        }

        static List<string> GetCases(XmlTextElement element)
        {
            var cases = new List<string>();
            for (var attribute = element.GetAttribute("case_1"); attribute != null; attribute = element.GetAttribute("case_" + (cases.Count + 1)))
            {
                cases.Add(attribute.Value);
            }
            return cases;
        }

        // Switch3 のように数の付いた名前も合わせる
        void SetCases(GraphNodePath path, List<string> cases)
        {
            for (var i = GetCases(Resolve(path)).Count; i > cases.Count; i--)
            {
                SetAttribute(path, "case_" + i, null);
            }
            for (var i = 0; i < cases.Count; i++)
            {
                SetAttribute(path, "case_" + (i + 1), cases[i]);
            }

            var element = Resolve(path);
            if (element.Name != "Switch" && cases.Count != 0) SetDocument(path, GetDocument(path).Rename(element, "Switch" + cases.Count));
        }
    }
}
