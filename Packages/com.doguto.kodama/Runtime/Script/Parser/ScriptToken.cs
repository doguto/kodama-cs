namespace Kodama
{
    internal struct ScriptToken
    {
        public ScriptTokenKind Kind;
        public string Text;
        public long Integer;
        public double Number;

        // text の中の位置
        public int At;
    }
}
