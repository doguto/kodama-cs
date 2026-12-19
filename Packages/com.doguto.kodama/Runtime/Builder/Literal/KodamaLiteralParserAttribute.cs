using System;

namespace Kodama
{
    // LiteralParser<T> を継承したクラスに付けると、起動時に LiteralParserRegistry に登録する
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class KodamaLiteralParserAttribute : Attribute
    {
    }
}
