using System;

namespace Kodama
{
    // 値の型ごとの操作. 型を知らない解析・生成のコードから使う
    internal abstract class SlotType
    {
        public abstract Type ValueType { get; }

        public abstract Slot Create();

        // 型にリテラルの読み方がある
        public abstract bool CanReadLiteral { get; }

        // 定義ファイルに書いたリテラルを読んだスロット. 読めなければ null
        public abstract Slot CreateLiteralSlot(string text);
    }

    // 型ごとに 1 つ. MakeGenericType を使わず、T が分かっている呼び出し元（ポートの宣言）から得る
    internal sealed class SlotType<T> : SlotType
    {
        public static readonly SlotType<T> Instance = new SlotType<T>();

        SlotType()
        {
        }

        public override Type ValueType => typeof(T);

        public override Slot Create() => new Slot<T>();

        public override bool CanReadLiteral => LiteralParserRegistry.GetParser<T>() != null;

        public override Slot CreateLiteralSlot(string text)
        {
            var parser = LiteralParserRegistry.GetParser<T>();
            if (parser == null || !parser.TryParse(text, out var value)) return null;
            return new Slot<T> { Value = value };
        }
    }
}
