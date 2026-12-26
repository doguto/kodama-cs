namespace Kodama
{
    internal sealed class ForceFailureNode : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => NodeResult.Failure;
    }
}
