namespace Kodama
{
    // ポート 1 つの宣言. ノードの型ごとに、Source Generator が配列（KodamaPorts）を生成する
    public abstract class PortSchema
    {
        public readonly string Name;
        public readonly bool IsOutput;

        private protected PortSchema(string name, bool isOutput)
        {
            Name = name;
            IsOutput = isOutput;
        }

        internal abstract SlotType Type { get; }

        // 書かなくてよい
        internal abstract bool HasDefault { get; }

        // 型にリテラルの読み方がある
        internal abstract bool CanReadLiteral { get; }

        // 既定値が無ければ null
        internal abstract Slot CreateDefaultSlot();

        // 定義ファイルに書いたリテラルを読んだスロット. 読めなければ null
        internal abstract Slot CreateLiteralSlot(string text);

        public static PortSchema In<T>(string name) => new PortSchema<T>(name, false, false, default);
        public static PortSchema In<T>(string name, T defaultValue) => new PortSchema<T>(name, false, true, defaultValue);
        public static PortSchema Out<T>(string name) => new PortSchema<T>(name, true, false, default);
    }

    internal sealed class PortSchema<T> : PortSchema
    {
        readonly bool hasDefault;
        readonly T defaultValue;

        public PortSchema(string name, bool isOutput, bool hasDefault, T defaultValue) : base(name, isOutput)
        {
            this.hasDefault = hasDefault;
            this.defaultValue = defaultValue;
        }

        internal override SlotType Type => SlotType<T>.Instance;

        internal override bool HasDefault => hasDefault;

        internal override bool CanReadLiteral => LiteralParserRegistry.GetParser<T>() != null;

        internal override Slot CreateDefaultSlot() => hasDefault ? new Slot<T> { Value = defaultValue } : null;

        internal override Slot CreateLiteralSlot(string text)
        {
            var parser = LiteralParserRegistry.GetParser<T>();
            if (parser == null || !parser.TryParse(text, out var value)) return null;
            return new Slot<T> { Value = value };
        }
    }
}
