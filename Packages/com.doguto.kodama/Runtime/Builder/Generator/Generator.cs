using System;
using System.Collections.Generic;

namespace Kodama
{
    // 入口のツリーの IR から TreeTemplate を作る. ノードを前順に並べ、それぞれを作る関数にする
    internal sealed class Generator
    {
        readonly List<NodeFactory> factories = new List<NodeFactory>();
        readonly SlotLayout layout;
        int maxDepth;

        Generator(SlotLayout layout) => this.layout = layout;

        // tree は strict な Analyzer で検査済みのもの
        public static TreeTemplate Generate(IrTree tree)
        {
            var keys = new List<BlackboardKey>();
            foreach (var pair in tree.Keys)
            {
                keys.Add(new BlackboardKey(pair.Key, pair.Value.Type));
            }
            var layout = new SlotLayout(keys.ToArray());

            var initialValues = new Slot[keys.Count];
            foreach (var variable in tree.Variables)
            {
                if (variable.InitialValue == null) continue;
                var index = layout.GetIndex(variable.Name);
                var type = keys[index].Type;

                // キーの型はポートで決まるので、スクリプトの型で読めた値でも範囲を外れることがある
                initialValues[index] = type.CreateLiteralSlot(variable.InitialValue) ?? throw new KodamaBuildException(
                    variable.Location,
                    $"<Variable {variable.Name}> initial_value: cannot read '{variable.InitialValue}' as {type.ValueType}");
            }

            var generator = new Generator(layout);
            generator.Add(tree.Root, 1);
            return new TreeTemplate(generator.factories.ToArray(), generator.maxDepth, layout, initialValues);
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
                    var createComponent = GetComponentFactory(action.Type, action.Ports);
                    factory = context => (Node)createComponent(context);
                    break;
                }
                case IrDecorator decorator:
                {
                    var child = Add(decorator.Child, depth + 1);
                    switch (decorator.Kind)
                    {
                        case IrDecoratorKind.Inverter: factory = context => new InverterNode { Child = child }; break;
                        case IrDecoratorKind.ForceSuccess: factory = context => new ForceSuccessNode { Child = child }; break;
                        case IrDecoratorKind.ForceFailure: factory = context => new ForceFailureNode { Child = child }; break;
                        case IrDecoratorKind.KeepRunningUntilFailure: factory = context => new KeepRunningUntilFailureNode { Child = child }; break;
                    }
                    break;
                }
                case IrRepeat repeat:
                {
                    var limit = repeat.Limit;
                    var child = Add(repeat.Child, depth + 1);
                    factory = context => new RepeatNode(limit) { Child = child };
                    break;
                }
                case IrRetry retry:
                {
                    var limit = retry.Limit;
                    var child = Add(retry.Child, depth + 1);
                    factory = context => new RetryNode(limit) { Child = child };
                    break;
                }
                case IrTimeout timeout:
                {
                    var milliseconds = timeout.Milliseconds;
                    var child = Add(timeout.Child, depth + 1);
                    factory = context => new TimeoutNode(milliseconds) { Child = child };
                    break;
                }
                case IrDelay delay:
                {
                    var milliseconds = delay.Milliseconds;
                    var child = Add(delay.Child, depth + 1);
                    factory = context => new DelayNode(milliseconds) { Child = child };
                    break;
                }
                case IrCustomDecorator decorator:
                {
                    var createComponent = GetComponentFactory(decorator.Type, decorator.Ports);
                    var child = Add(decorator.Child, depth + 1);
                    factory = context =>
                    {
                        var created = (DecoratorNode)createComponent(context);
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
                        case IrControlKind.Sequence: factory = context => new SequenceNode { Children = children }; break;
                        case IrControlKind.SequenceWithMemory: factory = context => new SequenceWithMemoryNode { Children = children }; break;
                        case IrControlKind.Fallback: factory = context => new FallbackNode { Children = children }; break;
                    }
                    break;
                }
                case IrParallel parallel:
                {
                    var success = parallel.SuccessThreshold;
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = context => new ParallelNode(success, failure, context.Nodes, context.MaxDepth, children);
                    break;
                }
                case IrParallelAll parallel:
                {
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = context => new ParallelAllNode(failure, context.Nodes, context.MaxDepth, children);
                    break;
                }
                case IrCustomControl control:
                {
                    var createComponent = GetComponentFactory(control.Type, control.Ports);
                    var children = AddChildren(control.Children, depth);
                    factory = context =>
                    {
                        var created = (ControlNode)createComponent(context);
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

        // 登録したノードを作り、ポートと [Inject] を結ぶ関数
        Func<InstantiateContext, KodamaComponent> GetComponentFactory(string type, IrPort[] ports)
        {
            var schema = ComponentRegistry.GetSchema(type);
            var create = schema.Factory;

            // リテラルと既定値のスロットは書き換わらないので、全個体で共有する. キーにつなぐポートは null で、keyIndices に番号を持つ
            var literals = new Slot[schema.Ports.Length];
            var keyIndices = new int[schema.Ports.Length];
            for (var i = 0; i < literals.Length; i++)
            {
                literals[i] = schema.Ports[i].CreateDefaultSlot();
                foreach (var port in ports)
                {
                    if (port.Name != schema.Ports[i].Name) continue;
                    literals[i] = port.IsKey ? null : schema.Ports[i].Type.CreateLiteralSlot(port.Text);
                    if (port.IsKey) keyIndices[i] = layout.GetIndex(port.Text);
                }
            }

            return context =>
            {
                var slots = new Slot[literals.Length];
                for (var i = 0; i < slots.Length; i++)
                {
                    slots[i] = literals[i] ?? context.Slots[keyIndices[i]];
                }
                var component = create();
                component.Bind(slots, context.InjectTable);
                return component;
            };
        }
    }
}
