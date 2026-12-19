namespace Kodama
{
    public abstract class DecoratorNode : Node
    {
        // ビルダーが設定する
        internal int Child;

        protected DecoratorNode() : base(false)
        {
        }

        protected NodeResult EnterChild() => NodeResult.EnterChild(Child);

        protected static NodeResult Stay() => NodeResult.Stay();
    }
}
