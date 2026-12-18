using System.Globalization;

namespace Kodama
{
    internal sealed class StringLiteralParser : LiteralParser<string>
    {
        public override bool TryParse(string text, out string value)
        {
            value = text;
            return true;
        }
    }

    internal sealed class BoolLiteralParser : LiteralParser<bool>
    {
        public override bool TryParse(string text, out bool value)
        {
            switch (text)
            {
                case "true":
                case "1":
                    value = true;
                    return true;
                case "false":
                case "0":
                    value = false;
                    return true;
                default:
                    value = false;
                    return false;
            }
        }
    }

    // 数値は C++ 版と同じく、前後の空白・桁区切り・16進数を読まない
    internal sealed class SByteLiteralParser : LiteralParser<sbyte>
    {
        public override bool TryParse(string text, out sbyte value) =>
            sbyte.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class ByteLiteralParser : LiteralParser<byte>
    {
        public override bool TryParse(string text, out byte value) =>
            byte.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class ShortLiteralParser : LiteralParser<short>
    {
        public override bool TryParse(string text, out short value) =>
            short.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class UShortLiteralParser : LiteralParser<ushort>
    {
        public override bool TryParse(string text, out ushort value) =>
            ushort.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class IntLiteralParser : LiteralParser<int>
    {
        public override bool TryParse(string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class UIntLiteralParser : LiteralParser<uint>
    {
        public override bool TryParse(string text, out uint value) =>
            uint.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class LongLiteralParser : LiteralParser<long>
    {
        public override bool TryParse(string text, out long value) =>
            long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class ULongLiteralParser : LiteralParser<ulong>
    {
        public override bool TryParse(string text, out ulong value) =>
            ulong.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class FloatLiteralParser : LiteralParser<float>
    {
        public override bool TryParse(string text, out float value) =>
            float.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value);
    }

    internal sealed class DoubleLiteralParser : LiteralParser<double>
    {
        public override bool TryParse(string text, out double value) =>
            double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value);
    }
}
