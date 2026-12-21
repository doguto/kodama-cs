namespace Kodama
{
    internal sealed class ParallelAllNode : ControlNode
    {
        readonly int failureThreshold;
        Strand[] strands;
        Status[] results;

        // しきい値は Builder が 1 から子の数までに直して渡す
        internal ParallelAllNode(int failureThreshold) : base(true)
        {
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
            var finished = 0;
            var failures = 0;

            for (var position = 0; position < strands.Length; position++)
            {
                var result = results[position];
                if (result == Status.Idle) strands[position].Start(Children[position]);
                if (result == Status.Idle || result == Status.Running) results[position] = result = strands[position].Tick();

                if (result == Status.Success || result == Status.Failure) finished++;
                if (result == Status.Failure) failures++;
            }

            if (finished < strands.Length) return Stay();

            var status = failures >= failureThreshold ? Status.Failure : Status.Success;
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
