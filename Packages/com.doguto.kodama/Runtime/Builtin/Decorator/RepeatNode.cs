namespace Kodama
{
    // 子が Success の間、limit 回まで子に入り直す. limit が負なら無限
    internal sealed class RepeatNode : DecoratorNode
    {
        readonly int limit;
        int count;

        internal RepeatNode(int limit)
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
            if (child == Status.Failure) return Done(Status.Failure);
            count++;
            if (limit >= 0 && count >= limit) return Done(Status.Success);
            return EnterChild();
        }
    }
}
