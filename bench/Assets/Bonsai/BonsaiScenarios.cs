using System;
using Bonsai.Core;
using Bonsai.Standard;
using UnityEngine;

namespace Bench.Bonsai
{
    // センサの値が変わったことと、1 tick の終わりを伝える
    sealed class BonsaiSignal
    {
        public event System.Action Changed;
        public bool IsYielded;

        public void NotifyChanged() => Changed?.Invoke();
    }

    sealed class BonsaiScenarioBuilder : ScenarioBuilder<BehaviourNode>
    {
        readonly BonsaiSignal signal;

        public BonsaiScenarioBuilder(RobotWorld world, BonsaiSignal signal) : base(world) => this.signal = signal;

        // 根の ConditionalAbort は親がないと中断しないので、Sequence で包む
        public BehaviourNode BuildRoot(Rule rule) => Sequence(Build(rule));

        protected override BehaviourNode Sequence(params BehaviourNode[] children) => Compose<Sequence>(children);
        protected override BehaviourNode Selector(params BehaviourNode[] children) => Compose<Selector>(children);
        protected override BehaviourNode Parallel(params BehaviourNode[] children) => Compose<Parallel>(children);

        protected override BehaviourNode Guard(Func<bool> condition, BehaviourNode child)
        {
            var node = Node<SensorGuard>();
            node.IsAllowed = condition;
            node.Signal = signal;
            node.SetChild(child);
            return node;
        }

        protected override BehaviourNode Retry(int attempts, BehaviourNode child)
        {
            var node = Node<Retry>();
            node.Limit = attempts;
            node.SetChild(child);
            return node;
        }

        protected override BehaviourNode Action(RobotAction action)
        {
            var node = Node<RobotTask>();
            node.Action = action;
            node.Signal = signal;
            return node;
        }

        protected override BehaviourNode Check(Func<bool> condition)
        {
            var node = Node<CheckTask>();
            node.Condition = condition;
            return node;
        }

        static T Node<T>() where T : BehaviourNode => ScriptableObject.CreateInstance<T>();

        static T Compose<T>(BehaviourNode[] children) where T : Composite
        {
            var node = Node<T>();
            node.SetChildren(children);
            return node;
        }
    }

    sealed class BonsaiScenarioTree : RobotWorldTree
    {
        readonly BonsaiSignal signal = new BonsaiSignal();
        readonly BehaviourTree tree = ScriptableObject.CreateInstance<BehaviourTree>();

        public BonsaiScenarioTree(RobotWorld world, Rule rule) : base(world)
        {
            tree.SetNodes(new BonsaiScenarioBuilder(world, signal).BuildRoot(rule));
            tree.Start();
        }

        public override void Tick()
        {
            if (world.IsChanged)
            {
                world.IsChanged = false;
                signal.NotifyChanged();
            }
            if (!tree.IsRunning()) tree.BeginTraversal();
            signal.IsYielded = false;
            do
            {
                tree.Update();
            }
            while (tree.IsRunning() && !signal.IsYielded);
        }

        public override void Destroy()
        {
            foreach (var node in tree.Nodes)
            {
                UnityEngine.Object.DestroyImmediate(node);
            }
            UnityEngine.Object.DestroyImmediate(tree);
        }
    }

    // センサの値が変わったときだけ確かめ直す
    sealed class SensorGuard : ConditionalAbort
    {
        public Func<bool> IsAllowed;
        public BonsaiSignal Signal;

        void OnEnable() => abortType = AbortType.Self;

        public override bool Condition() => IsAllowed();

        protected override void OnObserverBegin() => Signal.Changed += Evaluate;

        protected override void OnObserverEnd() => Signal.Changed -= Evaluate;
    }

    sealed class CheckTask : Task
    {
        public Func<bool> Condition;

        public override Status Run() => Condition() ? Status.Success : Status.Failure;
    }

    sealed class RobotTask : Task
    {
        public RobotAction Action;
        public BonsaiSignal Signal;
        bool isRunning;

        public override void OnEnter()
        {
            Action.Start();
            isRunning = true;
        }

        public override Status Run()
        {
            var result = Action.Tick();
            if (result == ActionResult.Running)
            {
                Signal.IsYielded = true;
                return Status.Running;
            }
            isRunning = false;
            return result == ActionResult.Success ? Status.Success : Status.Failure;
        }

        public override void OnExit()
        {
            if (isRunning) Action.Halt();
            isRunning = false;
        }
    }
}
