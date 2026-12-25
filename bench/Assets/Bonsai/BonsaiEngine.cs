using System.Linq;
using Bonsai.Core;
using Bonsai.Standard;
using UnityEngine;

namespace Bench.Bonsai
{
    // Bonsai の Update はノードを 1 つしか進めない. ほかと同じ動きにするため、根が終わるか葉が Running を返すまでを 1 tick とする
    sealed class BonsaiEngine : Engine
    {
        BehaviourTree delivery;

        public override string Name => "bonsai";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => All.Add(new BonsaiEngine());

        public override BenchTree Create(Case benchCase, int size)
        {
            var root = CreateRoot(benchCase, size);
            return root == null ? null : new BonsaiTree(CreateBlueprint(root));
        }

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot) => new BonsaiScenarioTree(new RobotWorld(robot), rule);

        public override DeliveryTree CreateDelivery()
        {
            if (delivery == null) delivery = CreateBlueprint(CreateDeliveryRoot());
            return new BonsaiTree(delivery);
        }

        static BehaviourNode CreateRoot(Case benchCase, int size)
        {
            switch (benchCase)
            {
                case Case.Leaf: return Node<Noop>();
                case Case.Wide: return Compose<Sequence>(Enumerable.Range(0, size).Select(_ => (BehaviourNode)Node<Noop>()).ToArray());
                case Case.Script: return Compose<Sequence>(Enumerable.Range(0, size).Select(_ => (BehaviourNode)Node<Increment>()).ToArray());
            }
            if (benchCase != Case.Depth && benchCase != Case.Check) return null;

            BehaviourNode node = Node<Running>();
            for (var i = 0; i < size; i++)
            {
                node = benchCase == Case.Depth ? Compose<Sequence>(node) : Decorate<IsPositive>(node);
            }
            return node;
        }

        static BehaviourNode CreateDeliveryRoot()
        {
            var timeLimit = Decorate<WaitTimeLimit>(Node<WaitForItem>());
            timeLimit.Seconds = 3;
            var retry = Decorate<Retry>(Node<Grasp>());
            retry.Limit = 3;
            var charge = Node<Charge>();
            charge.Target = 90;
            return Compose<Selector>(
                Decorate<IsBatteryEnough>(Compose<Sequence>(
                    Compose<Selector>(Node<IsHolding>(), Compose<Sequence>(MoveTo("conveyor", 40), timeLimit, retry)),
                    MoveTo("shelf", 40),
                    Node<Deliver>())),
                Compose<Sequence>(MoveTo("dock", 30), charge));
        }

        static BehaviourTree CreateBlueprint(BehaviourNode root)
        {
            var tree = ScriptableObject.CreateInstance<BehaviourTree>();
            tree.SetNodes(root);
            return tree;
        }

        static T Node<T>() where T : BehaviourNode => ScriptableObject.CreateInstance<T>();

        static T Compose<T>(params BehaviourNode[] children) where T : Composite
        {
            var node = Node<T>();
            node.SetChildren(children);
            return node;
        }

        static T Decorate<T>(BehaviourNode child) where T : Decorator
        {
            var node = Node<T>();
            node.SetChild(child);
            return node;
        }

        static MoveTo MoveTo(string goal, int ticks)
        {
            var node = Node<MoveTo>();
            node.Goal = goal;
            node.Ticks = ticks;
            return node;
        }
    }

    // イベント駆動の条件と、1 tick の終わりを伝える
    sealed class BonsaiWorld
    {
        public readonly World Values = new World();
        public event System.Action BatteryChanged;
        public bool IsYielded;

        public void NotifyBatteryChanged() => BatteryChanged?.Invoke();
    }

    interface IBonsaiWorldUser
    {
        BonsaiWorld World { set; }
    }

    // BonsaiTreeComponent と同じく、元のツリーを Clone して使う
    sealed class BonsaiTree : WorldTree
    {
        readonly BehaviourTree tree;
        readonly BonsaiWorld bonsaiWorld;
        bool isBatteryChanged;

        public BonsaiTree(BehaviourTree blueprint) : this(blueprint, new BonsaiWorld())
        {
        }

        BonsaiTree(BehaviourTree blueprint, BonsaiWorld bonsaiWorld) : base(bonsaiWorld.Values)
        {
            this.bonsaiWorld = bonsaiWorld;
            tree = BehaviourTree.Clone(blueprint);
            foreach (var node in tree.Nodes)
            {
                if (node is IBonsaiWorldUser user) user.World = bonsaiWorld;
            }
            tree.Start();
        }

        public override void SetSensors(int battery, int itemVisible)
        {
            isBatteryChanged |= world.Battery != battery;
            base.SetSensors(battery, itemVisible);
        }

        public override void Tick()
        {
            if (isBatteryChanged)
            {
                isBatteryChanged = false;
                bonsaiWorld.NotifyBatteryChanged();
            }
            if (!tree.IsRunning()) tree.BeginTraversal();
            bonsaiWorld.IsYielded = false;
            do
            {
                tree.Update();
            }
            while (tree.IsRunning() && !bonsaiWorld.IsYielded);
        }

        public override void Destroy()
        {
            foreach (var node in tree.Nodes)
            {
                Object.DestroyImmediate(node);
            }
            Object.DestroyImmediate(tree);
        }
    }

    abstract class BenchTask : Task, IBonsaiWorldUser
    {
        protected World world;
        BonsaiWorld bonsaiWorld;

        public BonsaiWorld World
        {
            set
            {
                bonsaiWorld = value;
                world = value.Values;
            }
        }

        protected Status RunUntil(bool isDone)
        {
            if (isDone) return Status.Success;
            bonsaiWorld.IsYielded = true;
            return Status.Running;
        }
    }

    sealed class Noop : BenchTask
    {
        public override Status Run()
        {
            world.Sink++;
            return Status.Success;
        }
    }

    sealed class Increment : BenchTask
    {
        public override Status Run()
        {
            world.X++;
            return Status.Success;
        }
    }

    sealed class Running : BenchTask
    {
        public override Status Run() => RunUntil(false);
    }

    sealed class IsHolding : BenchTask
    {
        public override Status Run() => world.Holding != 0 ? Status.Success : Status.Failure;
    }

    sealed class MoveTo : BenchTask
    {
        public string Goal;
        public int Ticks;
        string target;
        int elapsed;

        public override void OnEnter()
        {
            target = Goal;
            elapsed = 0;
        }

        public override Status Run() => RunUntil(++elapsed >= Ticks);
    }

    sealed class WaitForItem : BenchTask
    {
        public override Status Run() => RunUntil(world.ItemVisible > 0);
    }

    sealed class Grasp : BenchTask
    {
        public override Status Run() => world.TryGrasp() ? Status.Success : Status.Failure;
    }

    sealed class Deliver : BenchTask
    {
        public override Status Run()
        {
            world.Deliver();
            return Status.Success;
        }
    }

    sealed class Charge : BenchTask
    {
        public int Target;

        public override Status Run() => RunUntil(world.TryFinishCharging(Target));

        public override void OnExit() => world.Charging = 0;
    }

    // 値が変わったと知らされたときだけ確かめ直す
    sealed class IsPositive : ConditionalAbort, IBonsaiWorldUser
    {
        BonsaiWorld world;

        public BonsaiWorld World
        {
            set => world = value;
        }

        void OnEnable() => abortType = AbortType.Self;

        public override bool Condition() => world.Values.X > 0;
    }

    sealed class IsBatteryEnough : ConditionalAbort, IBonsaiWorldUser
    {
        BonsaiWorld world;

        public BonsaiWorld World
        {
            set => world = value;
        }

        void OnEnable() => abortType = AbortType.Self;

        public override bool Condition() => world.Values.Battery >= 30;

        protected override void OnObserverBegin() => world.BatteryChanged += Evaluate;

        protected override void OnObserverEnd() => world.BatteryChanged -= Evaluate;
    }

    // ライブラリにない
    sealed class Retry : Decorator
    {
        public int Limit;
        int attempts;

        public override void OnEnter()
        {
            attempts = 0;
            base.OnEnter();
        }

        public override Status Run()
        {
            var status = Iterator.LastChildExitStatus.GetValueOrDefault(Status.Failure);
            if (status != Status.Failure || ++attempts >= Limit) return status;
            Iterator.Traverse(child);
            return Status.Running;
        }
    }

    // ライブラリの TimeLimit は、子に入る条件が「時間切れ」になっていて子を実行しない. 直したものを使う
    sealed class WaitTimeLimit : ConditionalAbort
    {
        public float Seconds;
        readonly global::Bonsai.Utility.Timer timer = new global::Bonsai.Utility.Timer();

        void OnEnable() => abortType = AbortType.Self;

        public override void OnStart()
        {
            timer.interval = Seconds;
            timer.OnTimeout += Evaluate;
        }

        public override void OnEnter()
        {
            Tree.AddTimer(timer);
            timer.Start();
            base.OnEnter();
        }

        public override void OnExit()
        {
            Tree.RemoveTimer(timer);
            base.OnExit();
        }

        public override bool Condition() => !timer.IsDone;
    }
}
