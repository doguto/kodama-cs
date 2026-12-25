namespace Kodama
{
    internal sealed class SequenceNode : ControlNode
    {
        int position;

        public override NodeResult Tick()
        {
            if (ChildCount == 0) return NodeResult.Success;
            return EnterChild(position);
        }

        public override NodeResult Next(Status child)
        {
            if (child == Status.Failure)
            {
                position = 0;
                return NodeResult.Failure;
            }

            if (++position < ChildCount) return EnterChild(position);

            position = 0;
            return NodeResult.Success;
        }

        public override void Halt() => position = 0;
    }
}
