namespace Kodama
{
    internal sealed class ParallelNode : ControlNode
    {
        readonly int successThreshold;
        readonly int failureThreshold;
        readonly Strand[] strands;
        readonly Status[] results;

        // しきい値は Builder が 1 から子の数までに直して渡す
        // nodes は Tree に渡す配列そのもの. 中身はあとで詰めてよい
        internal ParallelNode(int successThreshold, int failureThreshold, Node[] nodes, int maxDepth, Context context, int[] children) : base(true)
        {
            this.successThreshold = successThreshold;
            this.failureThreshold = failureThreshold;
            Children = children;
            strands = new Strand[children.Length];
            for (var position = 0; position < strands.Length; position++)
            {
                strands[position] = new Strand(nodes, maxDepth, context.Blackboard);
            }

            results = new Status[children.Length];
        }

        public override NodeResult Tick()
        {
            var successes = 0;
            var failures = 0;

            for (var position = 0; position < strands.Length; position++)
            {
                var result = results[position];
                if (result == Status.Idle) strands[position].Start(Children[position]);
                if (result == Status.Idle || result == Status.Running) results[position] = result = strands[position].Tick();

                if (result == Status.Success) successes++;
                else if (result == Status.Failure) failures++;

                if (successes >= successThreshold || failures >= failureThreshold) break;
            }

            if (successes < successThreshold && failures < failureThreshold) return NodeResult.Running;

            var finalResult = successes >= successThreshold ? NodeResult.Success : NodeResult.Failure;
            Halt();
            return finalResult;
        }

        public override void Halt()
        {
            for (var position = 0; position < strands.Length; position++)
            {
                strands[position].Halt();
                results[position] = Status.Idle;
            }
        }
    }
}
