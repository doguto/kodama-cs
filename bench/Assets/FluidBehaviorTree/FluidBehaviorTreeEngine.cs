using System;
using CleverCrow.Fluid.BTs.Decorators;
using CleverCrow.Fluid.BTs.TaskParents;
using CleverCrow.Fluid.BTs.TaskParents.Composites;
using CleverCrow.Fluid.BTs.Tasks;
using CleverCrow.Fluid.BTs.Tasks.Actions;
using CleverCrow.Fluid.BTs.Trees;
using UnityEngine;

namespace Bench.FluidBehaviorTree
{
    sealed class FluidBehaviorTreeEngine : Engine
    {
        public override string Name => "fluid";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => All.Add(new FluidBehaviorTreeEngine());

        public override BenchTree Create(Case benchCase, int size)
        {
            var world = new World();
            var tree = new BehaviorTree(null);
            ITaskParent parent = tree.Root;
            switch (benchCase)
            {
                case Case.Leaf:
                    tree.AddNode(parent, new Noop { World = world });
                    break;
                case Case.Wide:
                    parent = Add(tree, parent, new Sequence());
                    for (var i = 0; i < size; i++) tree.AddNode(parent, new Noop { World = world });
                    break;
                case Case.Script:
                    parent = Add(tree, parent, new Sequence());
                    for (var i = 0; i < size; i++) tree.AddNode(parent, new Increment { World = world });
                    break;
                case Case.Depth:
                    for (var i = 0; i < size; i++) parent = Add(tree, parent, new Sequence());
                    tree.AddNode(parent, new Running());
                    break;
                case Case.Check:
                    for (var i = 0; i < size; i++) parent = Add(tree, parent, new Guard { Condition = () => world.X > 0 });
                    tree.AddNode(parent, new Running());
                    break;
                default: return null;
            }
            return new FluidTree(tree, world);
        }

        static ITaskParent Add(BehaviorTree tree, ITaskParent parent, ITaskParent child)
        {
            tree.AddNode(parent, child);
            return child;
        }

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot) => new FluidScenarioTree(new RobotWorld(robot), rule);

        public override DeliveryTree CreateDelivery()
        {
            var world = new World();
            var tree = new BehaviorTree(null);
            var root = Add(tree, tree.Root, new Selector());

            var deliver = Add(tree, Add(tree, root, new Guard { Condition = () => world.Battery >= 30 }), new Sequence());
            var pickUpIfNeeded = Add(tree, deliver, new Selector());
            tree.AddNode(pickUpIfNeeded, new IsHolding { World = world });
            var pickUp = Add(tree, pickUpIfNeeded, new Sequence());
            tree.AddNode(pickUp, new MoveTo { Goal = "conveyor", Ticks = 40 });
            tree.AddNode(Add(tree, pickUp, new Timeout { Seconds = 3 }), new WaitForItem { World = world });
            tree.AddNode(Add(tree, pickUp, new Retry { Limit = 3 }), new Grasp { World = world });
            tree.AddNode(deliver, new MoveTo { Goal = "shelf", Ticks = 40 });
            tree.AddNode(deliver, new Deliver { World = world });

            var recharge = Add(tree, root, new Sequence());
            tree.AddNode(recharge, new MoveTo { Goal = "dock", Ticks = 30 });
            tree.AddNode(recharge, new Charge { World = world, Target = 90 });
            return new FluidTree(tree, world);
        }
    }

    sealed class FluidTree : WorldTree
    {
        readonly BehaviorTree tree;

        public FluidTree(BehaviorTree tree, World world) : base(world) => this.tree = tree;

        public override void Tick() => tree.Tick();
    }

    // Guard・Retry・Timeout はライブラリにない. Sequence・Selector は Running の子から再開し、条件を確かめ直さない
    sealed class Guard : DecoratorBase
    {
        public Func<bool> Condition;
        bool isRunning;

        protected override TaskStatus OnUpdate()
        {
            if (!Condition())
            {
                if (isRunning) Child.End();
                isRunning = false;
                return TaskStatus.Failure;
            }
            var status = Child.Update();
            isRunning = status == TaskStatus.Continue;
            return status;
        }
    }

    sealed class Retry : DecoratorBase
    {
        public int Limit;
        int attempts;

        protected override TaskStatus OnUpdate()
        {
            while (true)
            {
                var status = Child.Update();
                if (status == TaskStatus.Continue) return status;
                if (status == TaskStatus.Failure && ++attempts < Limit) continue;
                attempts = 0;
                return status;
            }
        }
    }

    sealed class Timeout : DecoratorBase
    {
        public double Seconds;
        double startedAt;
        bool isRunning;

        protected override TaskStatus OnUpdate()
        {
            if (!isRunning)
            {
                startedAt = Time.timeAsDouble;
                isRunning = true;
            }
            else if (Time.timeAsDouble - startedAt >= Seconds)
            {
                isRunning = false;
                Child.End();
                return TaskStatus.Failure;
            }
            var status = Child.Update();
            isRunning = status == TaskStatus.Continue;
            return status;
        }
    }

    sealed class Noop : ActionBase
    {
        public World World;

        protected override TaskStatus OnUpdate()
        {
            World.Sink++;
            return TaskStatus.Success;
        }
    }

    sealed class Increment : ActionBase
    {
        public World World;

        protected override TaskStatus OnUpdate()
        {
            World.X++;
            return TaskStatus.Success;
        }
    }

    sealed class Running : ActionBase
    {
        protected override TaskStatus OnUpdate() => TaskStatus.Continue;
    }

    sealed class IsHolding : ConditionBase
    {
        public World World;

        protected override bool OnUpdate() => World.Holding != 0;
    }

    sealed class MoveTo : ActionBase
    {
        public string Goal;
        public int Ticks;
        string target;
        int elapsed;

        protected override void OnStart()
        {
            target = Goal;
            elapsed = 0;
        }

        protected override TaskStatus OnUpdate() => ++elapsed >= Ticks ? TaskStatus.Success : TaskStatus.Continue;
    }

    sealed class WaitForItem : ActionBase
    {
        public World World;

        protected override TaskStatus OnUpdate() => World.ItemVisible > 0 ? TaskStatus.Success : TaskStatus.Continue;
    }

    sealed class Grasp : ActionBase
    {
        public World World;

        protected override TaskStatus OnUpdate() => World.TryGrasp() ? TaskStatus.Success : TaskStatus.Failure;
    }

    sealed class Deliver : ActionBase
    {
        public World World;

        protected override TaskStatus OnUpdate()
        {
            World.Deliver();
            return TaskStatus.Success;
        }
    }

    sealed class Charge : ActionBase
    {
        public World World;
        public int Target;

        protected override TaskStatus OnUpdate() => World.TryFinishCharging(Target) ? TaskStatus.Success : TaskStatus.Continue;
    }
}
