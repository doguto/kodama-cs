using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Composite = Unity.Behavior.Composite;
using Modifier = Unity.Behavior.Modifier;
using Object = UnityEngine.Object;

namespace Bench.UnityBehavior
{
    // ふつうはエディタのグラフで作る. ここでは internal の型を使い、同じ実行時のグラフをコードで組み立てる
    sealed class UnityBehaviorEngine : Engine
    {
        BehaviorGraph delivery;

        public override string Name => "unity_behavior";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => All.Add(new UnityBehaviorEngine());

        public override BenchTree Create(Case benchCase, int size)
        {
            var graph = CreateGraph();
            var x = AddVariable(graph, "x", 1);
            var root = CreateRoot(benchCase, size, x);
            if (root == null) return null;
            SetRoot(graph, root);
            return new UnityBehaviorTree(graph);
        }

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot) => new UnityBehaviorScenarioTree(new RobotWorld(robot), rule);

        public override DeliveryTree CreateDelivery()
        {
            if (delivery == null) delivery = CreateDeliveryGraph();
            return new UnityBehaviorDeliveryTree(delivery);
        }

        static Node CreateRoot(Case benchCase, int size, BlackboardVariable<int> x)
        {
            switch (benchCase)
            {
                case Case.Leaf: return new Noop();
                case Case.Wide: return Compose(new SequenceComposite(), Enumerable.Range(0, size).Select(_ => (Node)new Noop()).ToArray());
                case Case.Script: return Compose(new SequenceComposite(), Enumerable.Range(0, size).Select(_ => (Node)new Increment { X = x }).ToArray());
            }
            if (benchCase != Case.Depth && benchCase != Case.Check) return null;

            Node node = new Running();
            for (var i = 0; i < size; i++)
            {
                node = benchCase == Case.Depth
                    ? Compose(new SequenceComposite(), node)
                    : Decorate(new AbortModifier { Conditions = new List<Condition> { new IsNotPositive { X = x } } }, node);
            }
            return node;
        }

        static BehaviorGraph CreateDeliveryGraph()
        {
            var graph = CreateGraph();
            var battery = AddVariable(graph, "battery", 100);
            var itemVisible = AddVariable(graph, "item_visible", 0);
            var holding = AddVariable(graph, "holding", 0);
            var delivered = AddVariable(graph, "delivered", 0);
            var charging = AddVariable(graph, "charging", 0);

            var pickUp = Compose(
                new SequenceComposite(),
                new MoveTo { Goal = new BlackboardVariable<string>("conveyor"), Ticks = new BlackboardVariable<int>(40) },
                Decorate(new TimeOutModifier { Duration = new BlackboardVariable<float>(3) }, new WaitForItem { Visible = itemVisible }),
                Decorate(new Retry { Limit = 3 }, new Grasp { Holding = holding }));
            var deliver = Compose(
                new SequenceComposite(),
                Compose(new SelectorComposite(), new IsHolding { Holding = holding }, pickUp),
                new MoveTo { Goal = new BlackboardVariable<string>("shelf"), Ticks = new BlackboardVariable<int>(40) },
                new Deliver { Holding = holding, Delivered = delivered });
            var recharge = Compose(
                new SequenceComposite(),
                new MoveTo { Goal = new BlackboardVariable<string>("dock"), Ticks = new BlackboardVariable<int>(30) },
                new Charge { Battery = battery, Target = new BlackboardVariable<int>(90), Charging = charging });
            var isBatteryLow = new IsBatteryLow { Battery = battery, Threshold = new BlackboardVariable<int>(30) };
            SetRoot(graph, Compose(
                new SelectorComposite(),
                Decorate(new AbortModifier { Conditions = new List<Condition> { isBatteryLow } }, deliver),
                recharge));
            return graph;
        }

        static BehaviorGraph CreateGraph()
        {
            var graph = ScriptableObject.CreateInstance<BehaviorGraph>();
            graph.Graphs.Add(new BehaviorGraphModule());
            return graph;
        }

        static void SetRoot(BehaviorGraph graph, Node root) => graph.RootGraph.Root = Decorate(new RepeatEveryTick(), root);

        static BlackboardVariable<int> AddVariable(BehaviorGraph graph, string name, int value)
        {
            graph.BlackboardReference.AddVariable(name, value);
            graph.BlackboardReference.GetVariable<int>(name, out var variable);
            return variable;
        }

        static Node Compose(Composite node, params Node[] children)
        {
            foreach (var child in children)
            {
                node.Add(child);
            }
            return node;
        }

        static Node Decorate(Modifier node, Node child)
        {
            node.Add(child);
            return node;
        }
    }

    // BehaviorGraphAgent と同じ手順で複製する
    sealed class GraphInstance
    {
        public readonly BehaviorGraph Graph;
        bool isStarted;

        public GraphInstance(BehaviorGraph source) => Graph = BehaviorGraph.AcquireInstance(null, source);

        public void Tick()
        {
            RepeatEveryTick.CurrentTick++;
            if (!isStarted)
            {
                isStarted = true;
                Graph.Start();
            }
            Graph.Tick();
        }

        public void Destroy() => Object.DestroyImmediate(Graph);
    }

    sealed class UnityBehaviorTree : BenchTree
    {
        readonly GraphInstance instance;

        public UnityBehaviorTree(BehaviorGraph source) => instance = new GraphInstance(source);

        public override void Tick() => instance.Tick();
        public override void Destroy() => instance.Destroy();
    }

    sealed class UnityBehaviorDeliveryTree : DeliveryTree
    {
        readonly GraphInstance instance;
        readonly BlackboardVariable<int> battery;
        readonly BlackboardVariable<int> itemVisible;
        readonly BlackboardVariable<int> holding;
        readonly BlackboardVariable<int> delivered;
        readonly BlackboardVariable<int> charging;

        public UnityBehaviorDeliveryTree(BehaviorGraph source)
        {
            instance = new GraphInstance(source);
            var blackboard = instance.Graph.BlackboardReference;
            blackboard.GetVariable("battery", out battery);
            blackboard.GetVariable("item_visible", out itemVisible);
            blackboard.GetVariable("holding", out holding);
            blackboard.GetVariable("delivered", out delivered);
            blackboard.GetVariable("charging", out charging);
        }

        public override int Holding => holding.Value;
        public override int Charging => charging.Value;
        public override int Delivered => delivered.Value;

        public override void SetSensors(int batteryValue, int itemVisibleValue)
        {
            battery.Value = batteryValue;
            itemVisible.Value = itemVisibleValue;
        }

        public override void Tick() => instance.Tick();
        public override void Destroy() => instance.Destroy();
    }

    // 標準の Start（Repeat を有効にしたもの）は Time.frameCount が変わるまで繰り返さない.
    // 1 フレームの中で何度も tick するため、同じことを tick の番号で行う
    [Serializable]
    sealed class RepeatEveryTick : Modifier
    {
        public static int CurrentTick;
        int startedTick;

        protected override Status OnStart() => StartChild();

        protected override Status OnUpdate()
        {
            if (startedTick == CurrentTick) return Status.Running;
            return Child.CurrentStatus is Status.Success or Status.Failure ? StartChild() : Status.Waiting;
        }

        Status StartChild()
        {
            startedTick = CurrentTick;
            return StartNode(Child) is Status.Success or Status.Failure ? Status.Running : Status.Waiting;
        }
    }

    // ライブラリにない
    [Serializable]
    sealed class Retry : Modifier
    {
        public int Limit;
        int attempts;

        protected override Status OnStart()
        {
            attempts = 0;
            return StartChild();
        }

        protected override Status OnUpdate() => Handle(Child.CurrentStatus);

        Status StartChild() => Handle(StartNode(Child));

        Status Handle(Status status)
        {
            if (status == Status.Success) return Status.Success;
            if (status != Status.Failure) return Status.Waiting;
            return ++attempts >= Limit ? Status.Failure : StartChild();
        }
    }

    [Serializable]
    sealed class Noop : Action
    {
        int sink;

        protected override Status OnStart()
        {
            sink++;
            return Status.Success;
        }
    }

    [Serializable]
    sealed class Increment : Action
    {
        [SerializeReference] public BlackboardVariable<int> X;

        protected override Status OnStart()
        {
            X.Value++;
            return Status.Success;
        }
    }

    [Serializable]
    sealed class Running : Action
    {
        protected override Status OnUpdate() => Status.Running;
    }

    [Serializable]
    sealed class IsHolding : Action
    {
        [SerializeReference] public BlackboardVariable<int> Holding;

        protected override Status OnStart() => Holding.Value != 0 ? Status.Success : Status.Failure;
    }

    [Serializable]
    sealed class MoveTo : Action
    {
        [SerializeReference] public BlackboardVariable<string> Goal;
        [SerializeReference] public BlackboardVariable<int> Ticks;
        string target;
        int elapsed;

        protected override Status OnStart()
        {
            target = Goal.Value;
            elapsed = 0;
            return Status.Running;
        }

        protected override Status OnUpdate() => ++elapsed >= Ticks.Value ? Status.Success : Status.Running;
    }

    [Serializable]
    sealed class WaitForItem : Action
    {
        [SerializeReference] public BlackboardVariable<int> Visible;

        protected override Status OnUpdate() => Visible.Value > 0 ? Status.Success : Status.Running;
    }

    [Serializable]
    sealed class Grasp : Action
    {
        [SerializeReference] public BlackboardVariable<int> Holding;
        int attempts;

        protected override Status OnStart()
        {
            if (++attempts % 2 == 1) return Status.Failure;
            Holding.Value = 1;
            return Status.Success;
        }
    }

    [Serializable]
    sealed class Deliver : Action
    {
        [SerializeReference] public BlackboardVariable<int> Holding;
        [SerializeReference] public BlackboardVariable<int> Delivered;

        protected override Status OnStart()
        {
            Holding.Value = 0;
            Delivered.Value++;
            return Status.Success;
        }
    }

    [Serializable]
    sealed class Charge : Action
    {
        [SerializeReference] public BlackboardVariable<int> Battery;
        [SerializeReference] public BlackboardVariable<int> Target;
        [SerializeReference] public BlackboardVariable<int> Charging;

        protected override Status OnUpdate()
        {
            var isDone = Battery.Value >= Target.Value;
            Charging.Value = isDone ? 0 : 1;
            return isDone ? Status.Success : Status.Running;
        }

        protected override void OnEnd() => Charging.Value = 0;
    }

    [Serializable]
    sealed class IsBatteryLow : Condition
    {
        [SerializeReference] public BlackboardVariable<int> Battery;
        [SerializeReference] public BlackboardVariable<int> Threshold;

        public override bool IsTrue() => Battery.Value < Threshold.Value;
    }

    [Serializable]
    sealed class IsNotPositive : Condition
    {
        [SerializeReference] public BlackboardVariable<int> X;

        public override bool IsTrue() => X.Value <= 0;
    }
}
