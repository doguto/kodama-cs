namespace Kodama
{
    internal sealed class ForceSuccessNode : DecoratorNode
    {
        public override NodeResult Tick() => EnterChild();

        public override NodeResult Next(Status child) => Done(Status.Success);
    }
}
