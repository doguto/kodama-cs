#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Kodama
{
    // Location の中に Location を持てないので、クラスで包む
    internal sealed class SubTreeCall
    {
        // <SubTree> の位置. それ自身も呼び出しの中なら、さらに Caller を持つ
        public readonly Location Location;

        public SubTreeCall(Location location)
        {
            Location = location;
        }
    }
}
#endif
