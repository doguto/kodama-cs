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
    }
}
