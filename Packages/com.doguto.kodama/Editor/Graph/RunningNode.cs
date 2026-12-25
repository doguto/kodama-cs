using System.Collections.Generic;

namespace Kodama.Editor
{
    // 実行時のノード 1 つ. 記録を、いま見せる状態に直す
    internal sealed class RunningNode
    {
        public readonly Node Node;
        public readonly List<RunningNode> Children = new List<RunningNode>();

        // Idle は、まだ入っていないか、途中で止められたもの
        public Status Status { get; private set; }

        RunningNode(Node node, Node[] nodes)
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
                        Children.Add(new RunningNode(nodes[child], nodes));
                    }
                    break;
                case DecoratorNode decorator:
                    Children.Add(new RunningNode(nodes[decorator.Child], nodes));
                    break;
            }
        }

        public static RunningNode Create(Tree tree) => new RunningNode(tree.Nodes[0], tree.Nodes);

        public void Refresh() => Refresh(0);

        // いくつかのノードで 1 つを表すときの状態. 動いているものがあれば Running、無ければ最後に入ったものの結果
        public static Status GetStatus(IReadOnlyList<RunningNode> nodes)
        {
            var status = Status.Idle;
            var order = 0L;
            foreach (var node in nodes)
            {
                if (node.Status == Status.Running) return Status.Running;
                if (node.Status == Status.Idle || node.Node.EnteredOrder < order) continue;
                status = node.Status;
                order = node.Node.EnteredOrder;
            }
            return status;
        }

        void AddChildren(Node[] children, Node[] nodes)
        {
            foreach (var child in children)
            {
                Children.Add(new RunningNode(child, nodes));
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
