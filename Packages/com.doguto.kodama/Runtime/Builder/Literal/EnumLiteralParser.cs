using System;

namespace Kodama
{
    // 名前だけを読む. 大文字小文字を区別し、数値やカンマ区切りの組み合わせは読まない
    internal sealed class EnumLiteralParser<T> : LiteralParser<T>
    {
        readonly string[] names = Enum.GetNames(typeof(T));
        readonly T[] values = (T[])Enum.GetValues(typeof(T));

        public override bool TryParse(string text, out T value)
        {
            var i = Array.IndexOf(names, text);
            value = i < 0 ? default : values[i];
            return i >= 0;
        }
    }
}
