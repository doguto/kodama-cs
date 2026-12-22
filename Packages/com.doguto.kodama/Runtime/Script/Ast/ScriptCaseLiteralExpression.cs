namespace Kodama
{
    // Switch の case の値. "1" を int とも string とも比べられるよう、比べる相手の型で読む
    internal sealed class ScriptCaseLiteralExpression : ScriptExpression
    {
        public readonly string Text;

        public ScriptCaseLiteralExpression(Location location, string text) : base(location)
        {
            Text = text;
        }
    }
}
