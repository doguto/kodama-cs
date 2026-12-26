namespace Kodama
{
    internal sealed class InverterNode : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => child == Status.Success ? NodeResult.Failure : NodeResult.Success;
    }
}
