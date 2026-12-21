namespace Kodama
{
    public abstract class DecoratorNode : Node
    {
        // Builder が設定
        internal int Child;

        protected DecoratorNode() : base(false)
        {
        }

        protected NodeResult EnterChild() => NodeResult.EnterChild(Child);

        protected static NodeResult Stay() => NodeResult.Stay();

        // Check を使うノードは Tick と Next で子に入るか終わるかし、子に入らずに Running で留まらない
        protected void EnableCheck() => NeedsCheck = true;
    }
}
