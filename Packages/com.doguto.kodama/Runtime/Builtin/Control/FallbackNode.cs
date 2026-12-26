namespace Kodama
{
    internal sealed class FallbackNode : ControlNode
    {
        int position;

        public override NodeResult Tick()
        {
            if (ChildCount == 0) return NodeResult.Failure;
            return EnterChild(position);
        }

        public override NodeResult Next(Status child)
        {
            if (child == Status.Success)
            {
                position = 0;
                return NodeResult.Success;
            }

            if (++position < ChildCount) return EnterChild(position);

            position = 0;
            return NodeResult.Failure;
        }

        public override void Halt() => position = 0;
    }
}
