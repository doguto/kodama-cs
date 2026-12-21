namespace Kodama
{
    // 失敗した子から入り直す
    internal sealed class SequenceWithMemoryNode : ControlNode
    {
        int position;

        public override NodeResult Tick()
        {
            if (ChildCount == 0) return Done(Status.Success);
            return EnterChild(position);
        }

        public override NodeResult Next(Status child)
        {
            if (child == Status.Failure) return Done(Status.Failure);

            if (++position < ChildCount) return EnterChild(position);

            position = 0;
            return Done(Status.Success);
        }

        public override void Halt() => position = 0;
    }
}
