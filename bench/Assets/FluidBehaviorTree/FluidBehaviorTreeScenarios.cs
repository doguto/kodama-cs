using System;
using CleverCrow.Fluid.BTs.TaskParents;
using CleverCrow.Fluid.BTs.TaskParents.Composites;
using CleverCrow.Fluid.BTs.Tasks;
using CleverCrow.Fluid.BTs.Tasks.Actions;
using CleverCrow.Fluid.BTs.Trees;

namespace Bench.FluidBehaviorTree
{
    sealed class FluidScenarioBuilder : ScenarioBuilder<ITask>
    {
        public FluidScenarioBuilder(RobotWorld world) : base(world)
        {
        }

        protected override ITask Sequence(params ITask[] children) => Add(new Sequence(), children);
        protected override ITask Selector(params ITask[] children) => Add(new Selector(), children);
        protected override ITask Parallel(params ITask[] children) => Add(new Parallel(), children);
        protected override ITask Guard(Func<bool> condition, ITask child) => Add(new Guard { Condition = condition }, child);
        protected override ITask Retry(int attempts, ITask child) => Add(new Retry { Limit = attempts }, child);
        protected override ITask Action(RobotAction action) => new RobotTask { Action = action };
        protected override ITask Check(Func<bool> condition) => new CheckTask { Condition = condition };

        static ITask Add(ITaskParent parent, params ITask[] children)
        {
            foreach (var child in children)
            {
                parent.AddChild(child);
            }
            return parent;
        }

        // 子は、木に加えるときに ParentTree を設定される
        public static void AddToTree(BehaviorTree tree, ITaskParent parent, ITask node)
        {
            var children = node is ITaskParent nodeParent ? nodeParent.Children.ToArray() : Array.Empty<ITask>();
            if (node is ITaskParent) node.Children.Clear();
            tree.AddNode(parent, node);
            foreach (var child in children)
            {
                AddToTree(tree, (ITaskParent)node, child);
            }
        }
    }

    sealed class FluidScenarioTree : RobotWorldTree
    {
        readonly BehaviorTree tree = new BehaviorTree(null);

        public FluidScenarioTree(RobotWorld world, Rule rule) : base(world)
            => FluidScenarioBuilder.AddToTree(tree, tree.Root, new FluidScenarioBuilder(world).Build(rule));

        public override void Tick() => tree.Tick();
    }

    sealed class CheckTask : ActionBase
    {
        public Func<bool> Condition;

        protected override TaskStatus OnUpdate() => Condition() ? TaskStatus.Success : TaskStatus.Failure;
    }

    sealed class RobotTask : ActionBase
    {
        public RobotAction Action;
        bool isRunning;

        protected override void OnStart()
        {
            Action.Start();
            isRunning = true;
        }

        protected override TaskStatus OnUpdate()
        {
            var result = Action.Tick();
            if (result == ActionResult.Running) return TaskStatus.Continue;
            isRunning = false;
            return result == ActionResult.Success ? TaskStatus.Success : TaskStatus.Failure;
        }

        protected override void OnExit()
        {
            if (isRunning) Action.Halt();
            isRunning = false;
        }
    }
}
