namespace Kodama
{
    internal sealed class InverterNode : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => Done(child == Status.Success ? Status.Failure : Status.Success);
    }
}
