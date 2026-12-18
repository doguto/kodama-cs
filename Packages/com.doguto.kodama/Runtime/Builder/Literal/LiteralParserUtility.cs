namespace Kodama
{
    internal static class LiteralParserUtility
    {
        static readonly FloatLiteralParser Float = new FloatLiteralParser();

        // カンマ区切りの小数. カンマの前後の空白は許す. 読めない要素があれば null
        public static float[] ParseFloats(string text)
        {
            var items = text.Split(',');
            var values = new float[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                if (!Float.TryParse(items[i].Trim(' '), out values[i])) return null;
            }
            return values;
        }
    }
}
