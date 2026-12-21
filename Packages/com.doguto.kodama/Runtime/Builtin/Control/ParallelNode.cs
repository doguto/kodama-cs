namespace Kodama
{
    internal sealed class ParallelNode : ControlNode
    {
        readonly int successThreshold;
        readonly int failureThreshold;
        Strand[] strands;
        Status[] results;

        // しきい値は Builder が 1 から子の数までに直して渡す
        internal ParallelNode(int successThreshold, int failureThreshold) : base(true)
        {
            this.successThreshold = successThreshold;
            this.failureThreshold = failureThreshold;
        }

        internal override void Attach(Tree tree)
        {
            strands = new Strand[ChildCount];
            for (var position = 0; position < strands.Length; position++) strands[position] = new Strand(tree);
            results = new Status[ChildCount];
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

            if (successes < successThreshold && failures < failureThreshold) return Stay();

            var status = successes >= successThreshold ? Status.Success : Status.Failure;
            Halt();
            return Done(status);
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
