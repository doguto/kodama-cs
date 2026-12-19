namespace Kodama
{
    // 子を1つ以上持つノード. 子は親と同じ strand に積まれるので、ControlNode 自身は Action に数えない.
    // Tick は入るときに呼ばれ、EnterChild(position) で子に入るか、Done で終わる. 子が終わると Next が呼ばれる
    public abstract class ControlNode : Node
    {
        // ビルダーが設定する. ツリーの中の添字
        internal int[] Children;

        protected ControlNode() : base(false)
        {
        }

        protected int ChildCount => Children.Length;

        protected abstract NodeResult Tick();

        protected virtual NodeResult Next(Status child) => Done(child);

        protected virtual void Halt()
        {
        }

        protected NodeResult EnterChild(int position) => NodeResult.EnterChild(Children[position]);

        protected static NodeResult Done(Status status) => NodeResult.Done(status);

        protected static NodeResult Stay() => NodeResult.Stay();

        internal sealed override NodeResult TickCore() => Tick();

        internal sealed override NodeResult NextCore(Status child) => Next(child);

        internal sealed override void HaltCore() => Halt();
    }
}
