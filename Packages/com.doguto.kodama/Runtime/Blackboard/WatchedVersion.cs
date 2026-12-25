namespace Kodama
{
    // While の条件が読むスロットの値が変わるたびに進む. Blackboard ごとに 1 つ.
    // 前に条件を確かめたときと同じなら、条件の結果も同じ
    internal sealed class WatchedVersion
    {
        public uint Value;
    }
}
