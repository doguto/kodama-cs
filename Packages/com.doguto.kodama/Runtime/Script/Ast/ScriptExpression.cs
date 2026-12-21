namespace Kodama
{
    // 式の木のノード. 種類ごとの派生クラスが、その種類に要るものだけを持つ
    internal abstract class ScriptExpression
    {
        public readonly Location Location;

        private protected ScriptExpression(Location location)
        {
            Location = location;
        }
    }
}
