using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Kodama
{
    // 組み込みにない型のリテラルの読み方. 継承して LiteralParsers.Add で登録する
    public abstract class LiteralParser<T>
    {
        public abstract bool TryParse(string text, out T value);
    }

    public static class LiteralParsers
    {
        // 読み方が既にある型（組み込みを含む）に別のクラスを登録するとエラー.
        // 同じクラスの再登録は許す. ドメインのリロードなしで Play し直すと登録が再び走るため
        public static void Add<T>(LiteralParser<T> parser)
        {
            if (parser == null) throw new ArgumentNullException(nameof(parser));
            var current = LiteralParsers<T>.Parser;
            if (current != null && current.GetType() != parser.GetType())
            {
                throw new ArgumentException($"{typeof(T)} is already read by {current.GetType()}");
            }
            LiteralParsers<T>.Parser = parser;
        }
    }

    internal static class LiteralParsers<T>
    {
        // 読めない型では null
        public static LiteralParser<T> Parser = typeof(T).IsEnum
            ? new EnumLiteralParser<T>()
            : (LiteralParser<T>)BuiltinLiteralParser.Find(typeof(T));
    }

    // 名前だけを読む. 大文字小文字を区別し、数値やカンマ区切りの組み合わせは読まない
    internal sealed class EnumLiteralParser<T> : LiteralParser<T>
    {
        static readonly string[] Names = Enum.GetNames(typeof(T));
        static readonly T[] Values = (T[])Enum.GetValues(typeof(T));

        public override bool TryParse(string text, out T value)
        {
            var i = Array.IndexOf(Names, text);
            value = i < 0 ? default : Values[i];
            return i >= 0;
        }
    }

    internal sealed class BuiltinLiteralParser<T> : LiteralParser<T>
    {
        public delegate bool Parse(string text, out T value);

        readonly Parse parse;

        public BuiltinLiteralParser(Parse parse) => this.parse = parse;

        public override bool TryParse(string text, out T value) => parse(text, out value);
    }

    // 数値は C++ 版と同じく、前後の空白・桁区切り・16進数を読まない
    internal static class BuiltinLiteralParser
    {
        const NumberStyles Integer = NumberStyles.AllowLeadingSign;
        const NumberStyles Real = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        static readonly Dictionary<Type, object> Parsers = new Dictionary<Type, object>
        {
            [typeof(string)] = new BuiltinLiteralParser<string>(String),
            [typeof(bool)] = new BuiltinLiteralParser<bool>(Bool),
            [typeof(sbyte)] = new BuiltinLiteralParser<sbyte>(SByte),
            [typeof(byte)] = new BuiltinLiteralParser<byte>(Byte),
            [typeof(short)] = new BuiltinLiteralParser<short>(Short),
            [typeof(ushort)] = new BuiltinLiteralParser<ushort>(UShort),
            [typeof(int)] = new BuiltinLiteralParser<int>(Int),
            [typeof(uint)] = new BuiltinLiteralParser<uint>(UInt),
            [typeof(long)] = new BuiltinLiteralParser<long>(Long),
            [typeof(ulong)] = new BuiltinLiteralParser<ulong>(ULong),
            [typeof(float)] = new BuiltinLiteralParser<float>(Float),
            [typeof(double)] = new BuiltinLiteralParser<double>(Double),
            [typeof(Vector2)] = new BuiltinLiteralParser<Vector2>(Vector2),
            [typeof(Vector3)] = new BuiltinLiteralParser<Vector3>(Vector3),
            [typeof(Vector4)] = new BuiltinLiteralParser<Vector4>(Vector4),
            [typeof(Quaternion)] = new BuiltinLiteralParser<Quaternion>(Quaternion),
            [typeof(Color)] = new BuiltinLiteralParser<Color>(Color),
        };

        public static object Find(Type type) => Parsers.TryGetValue(type, out var parser) ? parser : null;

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
