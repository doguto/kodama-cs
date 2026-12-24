using System.Collections.Generic;

namespace Kodama.Editor
{
    // ウィンドウの 1 行. 実行時のノードの記録を、いま見せる状態に直す
    internal sealed class TreeViewItem
    {
        public readonly Node Node;
        public readonly List<TreeViewItem> Children = new List<TreeViewItem>();

        // Idle は、まだ入っていないか、途中で止められたもの
        public Status Status { get; private set; }

        TreeViewItem(Node node, Node[] nodes)
        {
            Node = node;
            switch (node)
            {
                case SyncSequenceNode sequence:
                    AddChildren(sequence.Children, nodes);
                    break;
                case SyncFallbackNode fallback:
                    AddChildren(fallback.Children, nodes);
                    break;
                case ControlNode control:
                    foreach (var child in control.Children)
                    {
                        Children.Add(new TreeViewItem(nodes[child], nodes));
                    }
                    break;
                case DecoratorNode decorator:
                    Children.Add(new TreeViewItem(nodes[decorator.Child], nodes));
                    break;
            }
        }

        public static TreeViewItem Create(Tree tree) => new TreeViewItem(tree.Nodes[0], tree.Nodes);

        public void Refresh() => Refresh(0);

        void AddChildren(Node[] children, Node[] nodes)
        {
            foreach (var child in children)
            {
                Children.Add(new TreeViewItem(child, nodes));
            }
        }

        // 親がやり直すか止められたら、前の子の記録は残っていても見せない
        void Refresh(long parentOrder)
        {
            Status = Node.EnteredOrder > parentOrder ? Node.LastStatus : Status.Idle;
            var order = Status == Status.Idle ? long.MaxValue : Node.EnteredOrder;
            foreach (var child in Children)
            {
                child.Refresh(order);
            }
        }
    }
}
