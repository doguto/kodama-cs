using System;
using System.Linq;
using NPBehave;
using UnityEngine;
using Action = NPBehave.Action;
using Request = NPBehave.Action.Request;
using Result = NPBehave.Action.Result;

namespace Bench.NPBehave
{
    // Clock の 1 回の Update を 1 tick とする
    sealed class NPBehaveEngine : Engine
    {
        public override string Name => "npbehave";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => All.Add(new NPBehaveEngine());

        public override BenchTree Create(Case benchCase, int size)
        {
            var world = new World();
            var root = CreateRoot(benchCase, size, world);
            return root == null ? null : new NPBehaveTree(root, new Clock(), world);
        }

        static Node CreateRoot(Case benchCase, int size, World world)
        {
            switch (benchCase)
            {
                case Case.Leaf: return new Action(() => { world.Sink++; });
                case Case.Wide: return new Sequence(CreateMany(size, () => new Action(() => { world.Sink++; })));
                case Case.Script: return new Sequence(CreateMany(size, () => new Action(() => { world.X++; })));
                case Case.Depth: return Nest(size, child => new Sequence(child));
                // 間隔 0 の条件は毎 tick 確かめられる
                case Case.Check: return Nest(size, child => new Condition(() => world.X > 0, Stops.SELF, 0, 0, child));
                default: return null;
            }
        }

        static Node[] CreateMany(int count, Func<Node> create) => Enumerable.Range(0, count).Select(_ => create()).ToArray();

        static Node Nest(int count, Func<Node, Node> wrap)
        {
            Node node = new Action((bool isCanceled) => isCanceled ? Result.FAILED : Result.PROGRESS);
            for (var i = 0; i < count; i++)
            {
                node = wrap(node);
            }
            return node;
        }

        public override DeliveryTree CreateDelivery() => CreateDelivery(new Clock());

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot) => new NPBehaveScenarioTree(new RobotWorld(robot), rule);

        // 個体どうしで 1 つの Clock を共有するのが標準の使い方
        public override Crowd CreateCrowd() => new SharedClockCrowd(this);

        internal static NPBehaveTree CreateDelivery(Clock clock)
        {
            var world = new World();
            var pickUp = new Sequence(
                MoveTo("conveyor", 40),
                new TimeMax(3, 0, false, new Action((bool isCanceled) =>
                    isCanceled ? Result.FAILED : world.ItemVisible > 0 ? Result.SUCCESS : Result.PROGRESS)),
                new Retry(3, new Action(world.TryGrasp)));
            var deliver = new Sequence(
                new Selector(new Action(() => world.Holding != 0), pickUp),
                MoveTo("shelf", 40),
                new Action(world.Deliver));
            var recharge = new Sequence(
                MoveTo("dock", 30),
                new Action((bool isCanceled) =>
                {
                    if (isCanceled)
                    {
                        world.Charging = 0;
                        return Result.FAILED;
                    }
                    return world.TryFinishCharging(90) ? Result.SUCCESS : Result.PROGRESS;
                }));
            var root = new Selector(new Condition(() => world.Battery >= 30, Stops.SELF, 0, 0, deliver), recharge);
            return new NPBehaveTree(root, clock, world);
        }

        static Node MoveTo(string goal, int ticks)
        {
            var elapsed = 0;
            var target = "";
            return new Action(request =>
            {
                if (request == Request.CANCEL) return Result.FAILED;
                if (request == Request.START)
                {
                    target = goal;
                    elapsed = 0;
                }
                return ++elapsed >= ticks ? Result.SUCCESS : Result.PROGRESS;
            });
        }
    }

    // ライブラリにない
    sealed class Retry : Decorator
    {
        readonly int limit;
        int attempts;

        public Retry(int limit, Node decoratee) : base("Retry", decoratee) => this.limit = limit;

        protected override void DoStart()
        {
            attempts = 0;
            Decoratee.Start();
        }

        protected override void DoStop() => Decoratee.Stop();

        protected override void DoChildStopped(Node child, bool succeeded)
        {
            if (succeeded || IsStopRequested || ++attempts >= limit) Stopped(succeeded);
            else Decoratee.Start();
        }
    }

    sealed class NPBehaveTree : WorldTree
    {
        readonly Root root;
        readonly Clock clock;
        bool isStarted;

        public NPBehaveTree(Node node, Clock clock, World world) : base(world)
        {
            this.clock = clock;
            root = new Root(new Blackboard(clock), clock, node);
        }

        public void Start() => root.Start();

        public override void Tick()
        {
            if (isStarted)
            {
                clock.Update(0);
                return;
            }
            isStarted = true;
            Start();
        }
    }

    sealed class SharedClockCrowd : Crowd
    {
        readonly Clock clock = new Clock();

        public SharedClockCrowd(Engine engine) : base(engine)
        {
        }

        public override void Add()
        {
            var tree = NPBehaveEngine.CreateDelivery(clock);
            Trees.Add(tree);
            tree.Start();
        }

        public override void Tick() => clock.Update(0);
    }
}
