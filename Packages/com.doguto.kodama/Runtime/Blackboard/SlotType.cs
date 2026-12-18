using System;

namespace Kodama
{
    // 値の型ごとの操作. 型を知らない解析・生成のコードから使う
    internal abstract class SlotType
    {
        public abstract Type ValueType { get; }

        public abstract Slot Create();

        // 定義ファイルのリテラルを読んだ値を持つスロット. 読めなければ null
        public abstract Slot Parse(string text);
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

        public override Slot Parse(string text)
        {
            var parser = LiteralParsers<T>.Parser;
            if (parser == null || !parser.TryParse(text, out var value)) return null;
            return new Slot<T> { Value = value };
        }
    }
}
