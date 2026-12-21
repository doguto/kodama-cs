namespace Kodama
{
    // 子が Failure の間、limit 回まで子に入り直す. limit が負なら無限
    internal sealed class RetryNode : DecoratorNode
    {
        readonly int limit;
        int count;

        internal RetryNode(int limit)
        {
            this.limit = limit;
        }

        public override NodeResult Tick()
        {
            count = 0;
            return EnterChild();
        }

        public override NodeResult Next(Status child)
        {
            if (child == Status.Success) return Done(Status.Success);
            count++;
            if (limit >= 0 && count >= limit) return Done(Status.Failure);
            return EnterChild();
        }
    }
}
