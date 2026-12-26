namespace Kodama
{
    // 子が Success なら留まり、次の tick で子に入り直す
    internal sealed class KeepRunningUntilFailureNode : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => child == Status.Success ? NodeResult.Running : NodeResult.Failure;
    }
}
