using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Composite = Unity.Behavior.Composite;
using Modifier = Unity.Behavior.Modifier;

namespace Bench.UnityBehavior
{
    sealed class UnityBehaviorScenarioBuilder : ScenarioBuilder<Node>
    {
        public UnityBehaviorScenarioBuilder(RobotWorld world) : base(world)
        {
        }

        protected override Node Sequence(params Node[] children) => Compose(new SequenceComposite(), children);
        protected override Node Selector(params Node[] children) => Compose(new SelectorComposite(), children);
        protected override Node Parallel(params Node[] children) => Compose(new ParallelAllComposite(), children);
        protected override Node Guard(Func<bool> condition, Node child)
            => Decorate(new AbortModifier { Conditions = new List<Condition> { new IsNotAllowed { IsAllowed = condition } } }, child);
        protected override Node Retry(int attempts, Node child) => Decorate(new Retry { Limit = attempts }, child);
        protected override Node Action(RobotAction action) => new RunRobotAction { RobotAction = action };
        protected override Node Check(Func<bool> condition) => new CheckAction { Condition = condition };

        static Node Compose(Composite node, Node[] children)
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

    // 葉が普通の C# のオブジェクトを持ち、シリアライズでは複製できないので、個体ごとに組み立てる
    sealed class UnityBehaviorScenarioTree : RobotWorldTree
    {
        readonly BehaviorGraph graph;
        bool isStarted;

        public UnityBehaviorScenarioTree(RobotWorld world, Rule rule) : base(world)
        {
            graph = ScriptableObject.CreateInstance<BehaviorGraph>();
            var root = new RepeatEveryTick();
            root.Add(new UnityBehaviorScenarioBuilder(world).Build(rule));
            var module = new BehaviorGraphModule { Root = root };
            graph.Graphs.Add(module);
            module.InitializeNodes();
        }

        public override void Tick()
        {
            RepeatEveryTick.CurrentTick++;
            if (!isStarted)
            {
                isStarted = true;
                graph.Start();
            }
            graph.Tick();
        }

        public override void Destroy() => UnityEngine.Object.DestroyImmediate(graph);
    }

    [Serializable]
    sealed class IsNotAllowed : Condition
    {
        [NonSerialized] public Func<bool> IsAllowed;

        public override bool IsTrue() => !IsAllowed();
    }

    [Serializable]
    sealed class CheckAction : Action
    {
        [NonSerialized] public Func<bool> Condition;

        protected override Status OnStart() => Condition() ? Status.Success : Status.Failure;
    }

    [Serializable]
    sealed class RunRobotAction : Action
    {
        [NonSerialized] public RobotAction RobotAction;
        bool isRunning;

        protected override Status OnStart()
        {
            RobotAction.Start();
            isRunning = true;
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            var result = RobotAction.Tick();
            if (result == ActionResult.Running) return Status.Running;
            isRunning = false;
            return result == ActionResult.Success ? Status.Success : Status.Failure;
        }

        protected override void OnEnd()
        {
            if (isRunning) RobotAction.Halt();
            isRunning = false;
        }
    }
}
