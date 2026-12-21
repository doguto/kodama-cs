using System;
using System.Collections.Generic;

namespace Kodama.Tests
{
    // ビルダーの代わりに、ノードを前順に並べて Tree を組む
    sealed class TestTree
    {
        readonly Node node;
        readonly TestTree[] children;

        public TestTree(Node node, params TestTree[] children)
        {
            this.node = node;
            this.children = children;
        }

        public Tree Build()
        {
            var nodes = new List<Node>();
            var maxDepth = Add(nodes, 1);
            return new Tree(nodes.ToArray(), maxDepth);
        }

        int Add(List<Node> nodes, int depth)
        {
            nodes.Add(node);
            var indices = new int[children.Length];
            var maxDepth = depth;
            for (var position = 0; position < children.Length; position++)
            {
                indices[position] = nodes.Count;
                maxDepth = Math.Max(maxDepth, children[position].Add(nodes, depth + 1));
            }

            if (node is DecoratorNode decorator) decorator.Child = indices[0];
            if (node is ControlNode control) control.Children = indices;
            return maxDepth;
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

    // Reads 回 Context.Now を読んで記録し、Running を返す
    sealed class ReadNow : ActionNode
    {
        public int Reads = 1;
        public readonly List<double> Seen = new List<double>();

        protected override Status OnTick()
        {
            for (var read = 0; read < Reads; read++) Seen.Add(Context.Now);
            return Status.Running;
        }
    }

    sealed class Quick : SyncActionNode
    {
        public int Ticks;

        public override NodeResult Tick()
        {
            Ticks++;
            return Done(Status.Success);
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

            return Done(Status.Success);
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
            if (child != Status.Success || ++current == ChildCount) return Done(child);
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
            if (child != Status.Failure || ++current == ChildCount) return Done(child);
            return EnterChild(current);
        }
    }

    // Stop が真なら、子の実行中でも止めて Failure
    sealed class StopWhen : DecoratorNode
    {
        public bool Stop;
        public int Checks;
        public int Halts;

        public override NodeResult Tick() => Stop ? Done(Status.Failure) : EnterChild();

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

        public override NodeResult Next(Status child) => Done(child == Status.Success ? Status.Failure : Status.Success);
    }

    // 子に入らず、Count 回 Stay してから Success
    sealed class Hold : ControlNode
    {
        public int Count;
        public int Ticks;

        public override NodeResult Tick() => ++Ticks <= Count ? Stay() : Done(Status.Success);
    }
}
