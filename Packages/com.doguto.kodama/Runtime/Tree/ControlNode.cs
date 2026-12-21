namespace Kodama
{
    public abstract class ControlNode : Node
    {
        // Builder が設定
        internal int[] Children;

        protected ControlNode() : base(false)
        {
        }

        protected int ChildCount => Children.Length;

        protected NodeResult EnterChild(int position) => NodeResult.EnterChild(Children[position]);

        protected static NodeResult Stay() => NodeResult.Stay();

        // Check を使うノードは Tick と Next で子に入るか終わるかし、子に入らずに Running で留まらない
        protected void EnableCheck() => NeedsCheck = true;
    }
}
