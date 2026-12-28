using System;
using System.Collections.Generic;

namespace Kodama.Tests
{
    // ビルダーの代わりに、配列を先に確保してノードを前順に詰め、Tree を組む
    sealed class TestTree
    {
        readonly Node node;
        readonly Func<Node[], int, int[], Node> create;
        readonly TestTree[] children;

        public TestTree(Node node, params TestTree[] children)
        {
            this.node = node;
            this.children = children;
        }

        // Parallel のように、配列・最大の深さ・子の添字をコンストラクタで受け取るノード用
        public TestTree(Func<Node[], int, int[], Node> create, params TestTree[] children)
        {
            this.create = create;
            this.children = children;
        }

        public Tree Build(bool chainActions = false)
        {
            var nodes = new Node[Count()];
            var maxDepth = GetDepth();
            var next = 0;
            Fill(nodes, maxDepth, ref next);
            return new Tree(nodes, maxDepth, new Context(new Blackboard(), false, chainActions));
        }

        int Count()
        {
            var count = 1;
            foreach (var child in children)
            {
                count += child.Count();
            }

            return count;
        }

        int GetDepth()
        {
            var depth = 0;
            foreach (var child in children)
            {
                depth = Math.Max(depth, child.GetDepth());
            }

            return depth + 1;
        }

        void Fill(Node[] nodes, int maxDepth, ref int next)
        {
            var index = next++;
            var indices = new int[children.Length];
            for (var position = 0; position < children.Length; position++)
            {
                indices[position] = next;
                children[position].Fill(nodes, maxDepth, ref next);
            }

            var filled = node ?? create(nodes, maxDepth, indices);
            if (filled is DecoratorNode decorator) decorator.Child = indices[0];
            if (node is ControlNode control) control.Children = indices;
            nodes[index] = filled;
        }
    }

    // OnTick は Behavior を返す. 既定は Success
    sealed class ScriptedAction : ActionNode
    {
        public Func<Status> Behavior = () => Status.Success;
        public int Starts;
        public int Ticks;
        public int Halts;

        protected override void OnStart() => Starts++;

        protected override Status OnTick()
        {
            Ticks++;
            return Behavior();
        }

        protected override void OnHalt() => Halts++;
    }

    sealed class Quick : SyncActionNode
    {
        public int Ticks;

        public override NodeResult Tick()
        {
            Ticks++;
            return NodeResult.Success;
        }
    }

    sealed class Fail : SyncActionNode
    {
        public int Ticks;

        public override NodeResult Tick()
        {
            Ticks++;
            return NodeResult.Failure;
        }
    }

    // 呼ばれた順を Log に残す
    sealed class Mark : SyncActionNode
    {
        readonly string name;
        readonly List<string> log;
        public bool Throws;

        public Mark(string name, List<string> log)
        {
            this.name = name;
            this.log = log;
        }

        public override NodeResult Tick()
        {
            log.Add("t" + name);
            if (Throws)
            {
                Throws = false;
                throw new InvalidOperationException(name);
            }

            return NodeResult.Success;
        }

        public override void Halt() => log.Add("h" + name);
    }

    sealed class TestSequence : ControlNode
    {
        // あれば Halt を記録する
        public List<string> Log;
        public string Name;
        int current;

        public override NodeResult Tick()
        {
            current = 0;
            return EnterChild(0);
        }

        public override NodeResult Next(Status child)
        {
            if (child != Status.Success || ++current == ChildCount) return (NodeResult)child;
            return EnterChild(current);
        }

        public override void Halt() => Log?.Add("h" + Name);
    }

    sealed class TestFallback : ControlNode
    {
        int current;

        public override NodeResult Tick()
        {
            current = 0;
            return EnterChild(0);
        }

        public override NodeResult Next(Status child)
        {
            if (child != Status.Failure || ++current == ChildCount) return (NodeResult)child;
            return EnterChild(current);
        }
    }

    // Stop が真なら、子の実行中でも止めて Failure
    sealed class StopWhen : DecoratorNode
    {
        public bool Stop;
        public int Checks;
        public int Halts;

        public override NodeResult Tick() => Stop ? NodeResult.Failure : EnterChild();

        public override Status Check()
        {
            Checks++;
            return Stop ? Status.Failure : Status.Running;
        }

        public override void Halt() => Halts++;
    }

    sealed class TestInverter : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => child == Status.Success ? NodeResult.Failure : NodeResult.Success;
    }

    // 子に入らず、Count 回 Stay してから Success
    sealed class Hold : ControlNode
    {
        public int Count;
        public int Ticks;

        public override NodeResult Tick() => ++Ticks <= Count ? NodeResult.Running : NodeResult.Success;
    }
}
