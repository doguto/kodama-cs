using System;
using NPBehave;
using Action = NPBehave.Action;
using Request = NPBehave.Action.Request;
using Result = NPBehave.Action.Result;

namespace Bench.NPBehave
{
    sealed class NPBehaveScenarioBuilder : ScenarioBuilder<Node>
    {
        public NPBehaveScenarioBuilder(RobotWorld world) : base(world)
        {
        }

        protected override Node Sequence(params Node[] children) => new Sequence(children);
        protected override Node Selector(params Node[] children) => new Selector(children);
        protected override Node Parallel(params Node[] children)
            => new Parallel(global::NPBehave.Parallel.Policy.ALL, global::NPBehave.Parallel.Policy.ONE, children);
        protected override Node Guard(Func<bool> condition, Node child) => new Condition(condition, Stops.SELF, 0, 0, child);
        protected override Node Retry(int attempts, Node child) => new Retry(attempts, child);
        protected override Node Check(Func<bool> condition) => new Action(condition);

        protected override Node Action(RobotAction action) => new Action(request =>
        {
            if (request == Request.CANCEL)
            {
                action.Halt();
                return Result.FAILED;
            }
            if (request == Request.START) action.Start();
            switch (action.Tick())
            {
                case ActionResult.Running: return Result.PROGRESS;
                case ActionResult.Success: return Result.SUCCESS;
                default: return Result.FAILED;
            }
        });
    }

    sealed class NPBehaveScenarioTree : RobotWorldTree
    {
        readonly Clock clock = new Clock();
        readonly Root root;
        bool isStarted;

        public NPBehaveScenarioTree(RobotWorld world, Rule rule) : base(world)
            => root = new Root(new Blackboard(clock), clock, new NPBehaveScenarioBuilder(world).Build(rule));

        public override void Tick()
        {
            if (isStarted)
            {
                clock.Update(0);
                return;
            }
            isStarted = true;
            root.Start();
        }
    }
}
