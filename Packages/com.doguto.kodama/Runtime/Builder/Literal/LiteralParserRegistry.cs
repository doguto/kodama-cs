using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kodama
{
    public static class LiteralParserRegistry
    {
        static readonly Dictionary<Type, object> Parsers = new Dictionary<Type, object>
        {
            [typeof(string)] = new StringLiteralParser(),
            [typeof(bool)] = new BoolLiteralParser(),
            [typeof(sbyte)] = new SByteLiteralParser(),
            [typeof(byte)] = new ByteLiteralParser(),
            [typeof(short)] = new ShortLiteralParser(),
            [typeof(ushort)] = new UShortLiteralParser(),
            [typeof(int)] = new IntLiteralParser(),
            [typeof(uint)] = new UIntLiteralParser(),
            [typeof(long)] = new LongLiteralParser(),
            [typeof(ulong)] = new ULongLiteralParser(),
            [typeof(float)] = new FloatLiteralParser(),
            [typeof(double)] = new DoubleLiteralParser(),
            [typeof(Vector2)] = new Vector2LiteralParser(),
            [typeof(Vector3)] = new Vector3LiteralParser(),
            [typeof(Vector4)] = new Vector4LiteralParser(),
            [typeof(Quaternion)] = new QuaternionLiteralParser(),
            [typeof(Color)] = new ColorLiteralParser(),
        };

        // 読み方が既にある型（組み込みを含む）に別のクラスを登録するとエラー.
        // 同じクラスの再登録は許す. ドメインのリロードなしで Play し直すと登録が再び走るため
        public static void Add<T>(LiteralParser<T> parser)
        {
            if (parser == null) throw new ArgumentNullException(nameof(parser));
            var current = GetParser<T>();
            if (current != null && current.GetType() != parser.GetType())
            {
                throw new ArgumentException($"{typeof(T)} is already read by {current.GetType()}");
            }
            Parsers[typeof(T)] = parser;
        }

        // 読めない型では null
        internal static LiteralParser<T> GetParser<T>()
        {
            if (Parsers.TryGetValue(typeof(T), out var parser)) return (LiteralParser<T>)parser;
            if (!typeof(T).IsEnum) return null;

            var enumParser = new EnumLiteralParser<T>();
            Parsers.Add(typeof(T), enumParser);
            return enumParser;
        }
    }
}
