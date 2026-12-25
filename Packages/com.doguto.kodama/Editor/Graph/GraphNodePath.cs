using System.Collections.Generic;

namespace Kodama.Editor
{
    // 編集で XmlTextElement が作り直されても、同じ要素を引き直すための道順
    internal sealed class GraphNodePath
    {
        // null なら定義ファイルの中
        public GraphFragment Fragment;

        // 根からの、子の番号
        public readonly List<int> Indices = new List<int>();

        // parent の index 番目の子
        public GraphNodePath(GraphNodePath parent, int index)
        {
            Fragment = parent.Fragment;
            Indices.AddRange(parent.Indices);
            Indices.Add(index);
        }

        public GraphNodePath(GraphFragment fragment, XmlTextElement element)
        {
            Fragment = fragment;
            for (; element.Parent != null; element = element.Parent)
            {
                Indices.Insert(0, element.Parent.Children.IndexOf(element));
            }
        }

        public bool IsRoot => Indices.Count == 0;

        public int Index => Indices[Indices.Count - 1];

        public GraphNodePath GetParent()
        {
            var parent = new GraphNodePath(this, 0);
            parent.Indices.RemoveRange(Indices.Count - 1, 2);
            return parent;
        }

        // removed の要素が抜けたあとの番号に直す. removed の中の要素には使えない
        public void OnRemoved(GraphNodePath removed)
        {
            if (removed.Fragment != Fragment || removed.IsRoot) return;
            var depth = removed.Indices.Count - 1;
            if (IsUnder(removed, depth) && Indices[depth] > removed.Index) Indices[depth]--;
        }

        // inserted の場所に要素が入ったあとの番号に直す
        public void OnInserted(GraphNodePath inserted)
        {
            if (inserted.Fragment != Fragment) return;
            var depth = inserted.Indices.Count - 1;
            if (IsUnder(inserted, depth) && Indices[depth] >= inserted.Index) Indices[depth]++;
        }

        // 先頭の depth 個が other と同じで、それより深いか
        bool IsUnder(GraphNodePath other, int depth)
        {
            if (Indices.Count <= depth) return false;
            for (var i = 0; i < depth; i++)
            {
                if (Indices[i] != other.Indices[i]) return false;
            }
            return true;
        }
    }
}
