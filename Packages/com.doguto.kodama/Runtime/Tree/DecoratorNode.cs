namespace Kodama
{
    // 子を1つ持つノード. 子は親と同じ strand に積まれるので、DecoratorNode 自身は Action に数えない.
    // Tick は入るときに呼ばれ、EnterChild で子に入るか、Done で終わるか、Stay で先端に留まる（次の tick にまた Tick される）.
    // 子が終わると Next が呼ばれる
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
