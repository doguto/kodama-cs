using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Kodama
{
    public delegate bool TryParseLiteral<T>(string text, out T value);

    public static class LiteralParser
    {
        // 読み方が既にある型（組み込みを含む）に別の読み方を登録するとエラー.
        // 同じ読み方の再登録は何もしない. ドメインのリロードなしで Play し直すと登録が再び走るため
        public static void Add<T>(TryParseLiteral<T> parse)
        {
            if (parse == null) throw new ArgumentNullException(nameof(parse));
            var current = LiteralParser<T>.Parse;
            if (current != null && !current.Equals(parse)) throw new ArgumentException($"a literal parser for {typeof(T)} is already added");
            LiteralParser<T>.Parse = parse;
        }
    }

    internal static class LiteralParser<T>
    {
        // 読めない型では null
        public static TryParseLiteral<T> Parse = typeof(T).IsEnum
            ? EnumLiteral<T>.TryParse
            : (TryParseLiteral<T>)BuiltinLiteral.Find(typeof(T));
    }

    // 名前だけを読む. 大文字小文字を区別し、数値やカンマ区切りの組み合わせは読まない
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

    // 数値は C++ 版と同じく、前後の空白・桁区切り・16進数を読まない
    internal static class BuiltinLiteral
    {
        const NumberStyles Integer = NumberStyles.AllowLeadingSign;
        const NumberStyles Real = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        static readonly Dictionary<Type, Delegate> Parsers = new Dictionary<Type, Delegate>
        {
            [typeof(string)] = new TryParseLiteral<string>(String),
            [typeof(bool)] = new TryParseLiteral<bool>(Bool),
            [typeof(sbyte)] = new TryParseLiteral<sbyte>(SByte),
            [typeof(byte)] = new TryParseLiteral<byte>(Byte),
            [typeof(short)] = new TryParseLiteral<short>(Short),
            [typeof(ushort)] = new TryParseLiteral<ushort>(UShort),
            [typeof(int)] = new TryParseLiteral<int>(Int),
            [typeof(uint)] = new TryParseLiteral<uint>(UInt),
            [typeof(long)] = new TryParseLiteral<long>(Long),
            [typeof(ulong)] = new TryParseLiteral<ulong>(ULong),
            [typeof(float)] = new TryParseLiteral<float>(Float),
            [typeof(double)] = new TryParseLiteral<double>(Double),
            [typeof(Vector2)] = new TryParseLiteral<Vector2>(Vector2),
            [typeof(Vector3)] = new TryParseLiteral<Vector3>(Vector3),
            [typeof(Vector4)] = new TryParseLiteral<Vector4>(Vector4),
            [typeof(Quaternion)] = new TryParseLiteral<Quaternion>(Quaternion),
            [typeof(Color)] = new TryParseLiteral<Color>(Color),
        };

        public static Delegate Find(Type type) => Parsers.TryGetValue(type, out var parse) ? parse : null;

        static bool String(string text, out string value)
        {
            value = text;
            return true;
        }

        static bool Bool(string text, out bool value)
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

        static bool SByte(string text, out sbyte value) => sbyte.TryParse(text, Integer, Invariant, out value);
        static bool Byte(string text, out byte value) => byte.TryParse(text, Integer, Invariant, out value);
        static bool Short(string text, out short value) => short.TryParse(text, Integer, Invariant, out value);
        static bool UShort(string text, out ushort value) => ushort.TryParse(text, Integer, Invariant, out value);
        static bool Int(string text, out int value) => int.TryParse(text, Integer, Invariant, out value);
        static bool UInt(string text, out uint value) => uint.TryParse(text, Integer, Invariant, out value);
        static bool Long(string text, out long value) => long.TryParse(text, Integer, Invariant, out value);
        static bool ULong(string text, out ulong value) => ulong.TryParse(text, Integer, Invariant, out value);
        static bool Float(string text, out float value) => float.TryParse(text, Real, Invariant, out value);
        static bool Double(string text, out double value) => double.TryParse(text, Real, Invariant, out value);

        // "x,y"
        static bool Vector2(string text, out Vector2 value)
        {
            var f = Floats(text);
            var ok = f?.Length == 2;
            value = ok ? new Vector2(f[0], f[1]) : default;
            return ok;
        }

        // "x,y,z"
        static bool Vector3(string text, out Vector3 value)
        {
            var f = Floats(text);
            var ok = f?.Length == 3;
            value = ok ? new Vector3(f[0], f[1], f[2]) : default;
            return ok;
        }

        // "x,y,z,w"
        static bool Vector4(string text, out Vector4 value)
        {
            var f = Floats(text);
            var ok = f?.Length == 4;
            value = ok ? new Vector4(f[0], f[1], f[2], f[3]) : default;
            return ok;
        }

        // "x,y,z,w"
        static bool Quaternion(string text, out Quaternion value)
        {
            var f = Floats(text);
            var ok = f?.Length == 4;
            value = ok ? new Quaternion(f[0], f[1], f[2], f[3]) : default;
            return ok;
        }

        // "r,g,b" または "r,g,b,a". a を省くと 1
        static bool Color(string text, out Color value)
        {
            var f = Floats(text);
            var ok = f?.Length == 3 || f?.Length == 4;
            value = ok ? new Color(f[0], f[1], f[2], f.Length == 4 ? f[3] : 1f) : default;
            return ok;
        }

        // カンマ区切りの小数. カンマの前後の空白は許す. 読めない要素があれば null
        static float[] Floats(string text)
        {
            var items = text.Split(',');
            var values = new float[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                if (!float.TryParse(items[i].Trim(' '), Real, Invariant, out values[i])) return null;
            }
            return values;
        }
    }
}
