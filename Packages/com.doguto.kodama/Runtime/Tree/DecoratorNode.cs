using System.Runtime.CompilerServices;

namespace Kodama
{
    public abstract class DecoratorNode : Node
    {
        // Builder が設定
        internal int Child;

        protected DecoratorNode() : base(false)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected NodeResult EnterChild() => (NodeResult)~Child;
    }
}
