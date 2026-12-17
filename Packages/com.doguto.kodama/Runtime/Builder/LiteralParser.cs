using System;
using System.Globalization;
using UnityEngine;

namespace Kodama
{
    public delegate bool TryParseLiteral<T>(string text, out T value);

    // 組み込みにない型のリテラルの読み方を登録する. 同じ型に再び登録すると置き換える（ドメインのリロードなしで起動処理が再び走っても壊れないように）
    public static class LiteralParser
    {
        public static void Set<T>(TryParseLiteral<T> parse) =>
            LiteralParser<T>.Parse = parse ?? throw new ArgumentNullException(nameof(parse));
    }

    internal static class LiteralParser<T>
    {
        // 読めない型では null
        public static TryParseLiteral<T> Parse =
            (TryParseLiteral<T>)BuiltinLiteral.Find(typeof(T)) ?? (typeof(T).IsEnum ? EnumLiteral<T>.TryParse : null);
    }

    // 名前で読む. 大文字小文字を区別し、数値やカンマ区切りの組み合わせは受け付けない
    internal static class EnumLiteral<T>
    {
        static readonly string[] Names = Enum.GetNames(typeof(T));
        static readonly T[] Values = (T[])Enum.GetValues(typeof(T));

        public static bool TryParse(string text, out T value)
        {
            var i = Array.IndexOf(Names, text);
            value = i < 0 ? default : Values[i];
            return i >= 0;
        }
    }

    // C++ 版と同じく、前後の空白・桁区切り・16進数は受け付けない
    internal static class BuiltinLiteral
    {
        const NumberStyles Integer = NumberStyles.AllowLeadingSign;
        const NumberStyles Real = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static Delegate Find(Type type)
        {
            if (type == typeof(string)) return new TryParseLiteral<string>(String);
            if (type == typeof(bool)) return new TryParseLiteral<bool>(Bool);
            if (type == typeof(sbyte)) return new TryParseLiteral<sbyte>((string t, out sbyte v) => sbyte.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(byte)) return new TryParseLiteral<byte>((string t, out byte v) => byte.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(short)) return new TryParseLiteral<short>((string t, out short v) => short.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(ushort)) return new TryParseLiteral<ushort>((string t, out ushort v) => ushort.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(int)) return new TryParseLiteral<int>((string t, out int v) => int.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(uint)) return new TryParseLiteral<uint>((string t, out uint v) => uint.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(long)) return new TryParseLiteral<long>((string t, out long v) => long.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(ulong)) return new TryParseLiteral<ulong>((string t, out ulong v) => ulong.TryParse(t, Integer, Invariant, out v));
            if (type == typeof(float)) return new TryParseLiteral<float>((string t, out float v) => float.TryParse(t, Real, Invariant, out v));
            if (type == typeof(double)) return new TryParseLiteral<double>((string t, out double v) => double.TryParse(t, Real, Invariant, out v));
            if (type == typeof(Vector2)) return new TryParseLiteral<Vector2>(Vector2);
            if (type == typeof(Vector3)) return new TryParseLiteral<Vector3>(Vector3);
            if (type == typeof(Vector4)) return new TryParseLiteral<Vector4>(Vector4);
            if (type == typeof(Quaternion)) return new TryParseLiteral<Quaternion>(Quaternion);
            if (type == typeof(Color)) return new TryParseLiteral<Color>(Color);
            return null;
        }

        static bool String(string text, out string value)
        {
            value = text;
            return true;
        }

        static bool Bool(string text, out bool value)
        {
            value = text == "true" || text == "1";
            return value || text == "false" || text == "0";
        }

        // "x,y"
        static bool Vector2(string text, out Vector2 value)
        {
            Span<float> f = stackalloc float[2];
            var ok = Floats(text, f);
            value = new Vector2(f[0], f[1]);
            return ok;
        }

        // "x,y,z"
        static bool Vector3(string text, out Vector3 value)
        {
            Span<float> f = stackalloc float[3];
            var ok = Floats(text, f);
            value = new Vector3(f[0], f[1], f[2]);
            return ok;
        }

        // "x,y,z,w"
        static bool Vector4(string text, out Vector4 value)
        {
            Span<float> f = stackalloc float[4];
            var ok = Floats(text, f);
            value = new Vector4(f[0], f[1], f[2], f[3]);
            return ok;
        }

        // "x,y,z,w"
        static bool Quaternion(string text, out Quaternion value)
        {
            Span<float> f = stackalloc float[4];
            var ok = Floats(text, f);
            value = new Quaternion(f[0], f[1], f[2], f[3]);
            return ok;
        }

        // "r,g,b" または "r,g,b,a". a を省くと 1
        static bool Color(string text, out Color value)
        {
            Span<float> f = stackalloc float[4];
            f[3] = 1f;
            var hasAlpha = text.Split(',').Length == 4;
            var ok = Floats(text, hasAlpha ? f : f.Slice(0, 3));
            value = new Color(f[0], f[1], f[2], f[3]);
            return ok;
        }

        // カンマ区切りで、要素の数がちょうど values.Length のときだけ読める. カンマの前後の空白は許す
        static bool Floats(string text, Span<float> values)
        {
            var rest = text.AsSpan();
            for (var i = 0; i < values.Length; i++)
            {
                var comma = rest.IndexOf(',');
                var last = i == values.Length - 1;
                if (last != (comma < 0)) return false;
                var item = (last ? rest : rest.Slice(0, comma)).Trim(' ');
                if (!float.TryParse(item, Real, Invariant, out values[i])) return false;
                if (!last) rest = rest.Slice(comma + 1);
            }
            return true;
        }
    }
}
