using System;
using System.Collections.Generic;
using System.Linq;

namespace Kodama
{
    // 入口のツリーの IR から TreeTemplate を作る. ノードを前順に並べ、それぞれを作る関数にする
    internal sealed class Generator
    {
        readonly List<NodeFactory> factories = new List<NodeFactory>();
        readonly SlotLayout layout;
        readonly Dictionary<string, ScriptVariableType> variableTypes;
        readonly HashSet<int> watchedSlots = new HashSet<int>();
        int maxDepth;

        Generator(SlotLayout layout, Dictionary<string, ScriptVariableType> variableTypes)
        {
            this.layout = layout;
            this.variableTypes = variableTypes;
        }

        // tree は strict な Analyzer で検査済みのもの
        public static TreeTemplate Generate(IrTree tree)
        {
            var keys = new List<BlackboardKey>();
            var variableTypes = new Dictionary<string, ScriptVariableType>();
            foreach (var pair in tree.Keys)
            {
                keys.Add(new BlackboardKey(pair.Key, pair.Value.Type));
                variableTypes.Add(pair.Key, new ScriptVariableType(TreeAnalyzer.GetScriptType(pair.Value.Type), true));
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

            var generator = new Generator(layout, variableTypes);
            generator.Add(tree.Root, 1);
            return new TreeTemplate(generator.factories.ToArray(), generator.maxDepth, layout, initialValues, generator.watchedSlots.ToArray());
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
                case IrScript script:
                {
                    var createAssigners = ScriptCompiler.CompileStatements(script.Statements, variableTypes, layout, CompileCall);
                    factory = context => new ScriptNode(createAssigners(context));
                    break;
                }
                case IrConstant constant:
                    if (constant.Status == Status.Success) factory = context => new AlwaysSuccessNode();
                    else factory = context => new AlwaysFailureNode();
                    break;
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
                case IrIf ifNode:
                {
                    var createCondition = CompileCondition(ifNode.Condition);
                    var otherwise = ifNode.Otherwise;
                    var child = Add(ifNode.Child, depth + 1);
                    factory = context => new IfNode(createCondition(context), otherwise) { Child = child };
                    break;
                }
                case IrWhile whileNode:
                {
                    var createCondition = CompileCondition(whileNode.Condition);
                    var canSkipCheck = Watch(whileNode.Condition);
                    var otherwise = whileNode.Otherwise;
                    var loopCount = whileNode.LoopCount;
                    var child = Add(whileNode.Child, depth + 1);
                    factory = context => new WhileNode(createCondition(context), otherwise, loopCount) { Child = child, CanSkipCheck = canSkipCheck };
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
                case IrControl control when control.Kind == IrControlKind.SyncSequence || control.Kind == IrControlKind.SyncFallback:
                {
                    // 子は strand に積まれず番号が要らないので、factories から外して、このノードと一緒に作る
                    var createChildren = new NodeFactory[control.Children.Length];
                    for (var i = 0; i < createChildren.Length; i++)
                    {
                        var child = Add(control.Children[i], depth);
                        createChildren[i] = factories[child];
                        factories.RemoveAt(child);
                    }

                    if (control.Kind == IrControlKind.SyncSequence)
                    {
                        factory = context => new SyncSequenceNode { Children = Array.ConvertAll(createChildren, create => create(context)) };
                    }
                    else
                    {
                        factory = context => new SyncFallbackNode { Children = Array.ConvertAll(createChildren, create => create(context)) };
                    }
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
                case IrIfElse ifElse:
                {
                    var createCondition = CompileCondition(ifElse.Condition);
                    var children = AddChildren(new[] { ifElse.WhenTrue, ifElse.WhenFalse }, depth);
                    factory = context => new IfElseNode(createCondition(context)) { Children = children };
                    break;
                }
                case IrSwitch switchNode:
                {
                    var createCases = Array.ConvertAll(switchNode.Cases, CompileCondition);
                    var children = AddChildren(switchNode.Children, depth);
                    factory = context =>
                    {
                        var cases = new ScriptEvaluator<bool>[createCases.Length];
                        for (var i = 0; i < cases.Length; i++)
                        {
                            cases[i] = createCases[i](context);
                        }
                        return new SwitchNode(cases) { Children = children };
                    };
                    break;
                }
                case IrParallel parallel:
                {
                    var success = parallel.SuccessThreshold;
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = context => new ParallelNode(success, failure, context.Nodes, context.MaxDepth, context.Blackboard, children);
                    break;
                }
                case IrParallelAll parallel:
                {
                    var failure = parallel.FailureThreshold;
                    var children = AddChildren(parallel.Children, depth);
                    factory = context => new ParallelAllNode(failure, context.Nodes, context.MaxDepth, context.Blackboard, children);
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
                default: throw new InvalidOperationException($"unexpected node {node.GetType()}");
            }
            factories[index] = AddDebugInfo(factory, node.Name, node.Location);
            return index;
        }

        static NodeFactory AddDebugInfo(NodeFactory factory, string name, Location location)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return context =>
            {
                var node = factory(context);
                node.Name = name;
                node.Location = location;
                return node;
            };
#else
            return factory;
#endif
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

        ScriptFactory<ScriptEvaluator<bool>> CompileCondition(ScriptExpression condition) =>
            ScriptCompiler.CompileCondition(condition, variableTypes, layout, CompileCall);

        // 条件の結果がスロットの値だけで決まるなら、読むスロットを watchedSlots に加えて true
        bool Watch(ScriptExpression condition)
        {
            var slots = new List<int>();
            if (!CollectSlots(condition, slots)) return false;
            watchedSlots.UnionWith(slots);
            return true;
        }

        bool CollectSlots(ScriptExpression expression, List<int> slots)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    slots.Add(layout.GetIndex(variable.Name));
                    return true;
                case ScriptUnaryExpression unary:
                    return CollectSlots(unary.Operand, slots);
                case ScriptBinaryExpression binary:
                    return CollectSlots(binary.Left, slots) && CollectSlots(binary.Right, slots);
                case ScriptTernaryExpression ternary:
                    return CollectSlots(ternary.Condition, slots) && CollectSlots(ternary.WhenTrue, slots) && CollectSlots(ternary.WhenFalse, slots);
                case ScriptCallExpression call:
                    if (!ComponentRegistry.GetSchema(call.Name).IsPureFunction) return false;
                    foreach (var argument in call.Arguments)
                    {
                        if (argument.IsKey) slots.Add(layout.GetIndex(argument.Text));
                    }
                    return true;
                default:
                    return true;
            }
        }

        // 式の中の ScriptFunction の呼び出し. 引数はノードのポートと同じように結ぶ
        ScriptFactory<ScriptEvaluator<bool>> CompileCall(ScriptCallExpression call)
        {
            var ports = Array.ConvertAll(call.Arguments, argument => new IrPort(argument.Port, argument.IsKey, argument.Text));
            var createComponent = GetComponentFactory(call.Name, ports);
            return context => (ScriptFunction)createComponent(context);
        }

        // 登録したノードか ScriptFunction を作り、ポートと [KodamaInject] を結ぶ関数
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
                component.context = context.Context;
                component.Bind(slots, context.InjectTable);
                return component;
            };
        }
    }
}
