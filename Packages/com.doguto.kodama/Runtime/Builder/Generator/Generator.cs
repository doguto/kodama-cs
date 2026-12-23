using System;
using System.Collections.Generic;

namespace Kodama
{
    // 入口のツリーの IR から TreeTemplate を作る. ノードを前順に並べ、それぞれを作る関数にする
    internal sealed class Generator
    {
        readonly List<NodeFactory> factories = new List<NodeFactory>();
        int maxDepth;

        Generator()
        {
        }

        // tree は strict な Analyzer で検査済みのもの
        public static TreeTemplate Generate(IrTree tree)
        {
            var generator = new Generator();
            generator.Add(tree.Root, 1);
            return new TreeTemplate(generator.factories.ToArray(), generator.maxDepth);
        }

        // node とその子孫を前順に加え、node の番号を返す. depth は根を 1 とする深さ
        int Add(IrNode node, int depth)
        {
            maxDepth = Math.Max(maxDepth, depth);
            var index = factories.Count;
            factories.Add(null);

            NodeFactory factory = null;
            switch (node)
            {
                case IrAction action:
                {
                    var createComponent = GetComponentFactory(action, action.Type, action.Ports);
                    factory = (nodes, maxDepth) => (Node)createComponent();
                    break;
                }
                case IrDecorator decorator:
                {
                    var child = Add(decorator.Child, depth + 1);
                    switch (decorator.Kind)
                    {
                        case IrDecoratorKind.Inverter: factory = (nodes, maxDepth) => new InverterNode { Child = child }; break;
                        case IrDecoratorKind.ForceSuccess: factory = (nodes, maxDepth) => new ForceSuccessNode { Child = child }; break;
                        case IrDecoratorKind.ForceFailure: factory = (nodes, maxDepth) => new ForceFailureNode { Child = child }; break;
                        case IrDecoratorKind.KeepRunningUntilFailure: factory = (nodes, maxDepth) => new KeepRunningUntilFailureNode { Child = child }; break;
                    }
                    break;
                }
                case IrRepeat repeat:
                {
                    var limit = repeat.Limit;
                    var child = Add(repeat.Child, depth + 1);
                    factory = (nodes, maxDepth) => new RepeatNode(limit) { Child = child };
                    break;
                }
                case IrRetry retry:
                {
                    var limit = retry.Limit;
                    var child = Add(retry.Child, depth + 1);
                    factory = (nodes, maxDepth) => new RetryNode(limit) { Child = child };
                    break;
                }
                case IrTimeout timeout:
                {
                    var milliseconds = timeout.Milliseconds;
                    var child = Add(timeout.Child, depth + 1);
                    factory = (nodes, maxDepth) => new TimeoutNode(milliseconds) { Child = child };
                    break;
                }
                case IrDelay delay:
                {
                    var milliseconds = delay.Milliseconds;
                    var child = Add(delay.Child, depth + 1);
                    factory = (nodes, maxDepth) => new DelayNode(milliseconds) { Child = child };
                    break;
                }
                case IrCustomDecorator decorator:
                {
                    var createComponent = GetComponentFactory(decorator, decorator.Type, decorator.Ports);
                    var child = Add(decorator.Child, depth + 1);
                    factory = (nodes, maxDepth) =>
                    {
                        var created = (DecoratorNode)createComponent();
                        created.Child = child;
                        return created;
                    };
                    break;
                }
                case IrControl control:
                {
                    var children = AddChildren(control.Children, depth);
                    switch (control.Kind)
                    {
                        case IrControlKind.Sequence: factory = (nodes, maxDepth) => new SequenceNode { Children = children }; break;
                        case IrControlKind.SequenceWithMemory: factory = (nodes, maxDepth) => new SequenceWithMemoryNode { Children = children }; break;
                        case IrControlKind.Fallback: factory = (nodes, maxDepth) => new FallbackNode { Children = children }; break;
                    }
                    break;
                }
                case IrParallel parallel:
                {
                    var success = parallel.SuccessThreshold;
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = (nodes, maxDepth) => new ParallelNode(success, failure, nodes, maxDepth, children);
                    break;
                }
                case IrParallelAll parallel:
                {
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = (nodes, maxDepth) => new ParallelAllNode(failure, nodes, maxDepth, children);
                    break;
                }
                case IrCustomControl control:
                {
                    var createComponent = GetComponentFactory(control, control.Type, control.Ports);
                    var children = AddChildren(control.Children, depth);
                    factory = (nodes, maxDepth) =>
                    {
                        var created = (ControlNode)createComponent();
                        created.Children = children;
                        return created;
                    };
                    break;
                }
                default: throw new KodamaBuildException(node.Location, $"<{node.Name}> is not supported yet");
            }
            factories[index] = factory;
            return index;
        }

        int[] AddChildren(IrNode[] children, int depth)
        {
            var indices = new int[children.Length];
            for (var i = 0; i < indices.Length; i++)
            {
                indices[i] = Add(children[i], depth + 1);
            }
            return indices;
        }

        static Func<KodamaComponent> GetComponentFactory(IrNode node, string type, IrPort[] ports)
        {
            var schema = ComponentRegistry.GetSchema(type);
            if (schema.Ports.Length != 0 || ports.Length != 0) throw new KodamaBuildException(node.Location, $"ports of '{type}' are not supported yet");
            return schema.Factory;
        }
    }
}
