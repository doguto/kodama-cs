using System.Runtime.CompilerServices;

namespace Kodama
{
    public abstract class ControlNode : Node
    {
        // Builder が設定
        internal int[] Children;

        protected ControlNode() : base(false)
        {
        }

        private protected ControlNode(bool usesActionSlot) : base(usesActionSlot)
        {
        }

        protected int ChildCount => Children.Length;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected NodeResult EnterChild(int position) => (NodeResult)~Children[position];
    }
}
