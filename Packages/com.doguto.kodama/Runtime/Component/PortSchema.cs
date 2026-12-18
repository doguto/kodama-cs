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

        // 既定値が無ければ null
        internal abstract Slot CreateDefaultSlot();

        // 定義ファイルに書いたリテラルを読んだスロット. 読めなければ null
        internal abstract Slot CreateLiteralSlot(string text);

        public static PortSchema In<T>(string name) => new PortSchema<T>(name, false, false, default, null);
        public static PortSchema In<T>(string name, T defaultValue) => new PortSchema<T>(name, false, true, defaultValue, null);
        public static PortSchema Out<T>(string name) => new PortSchema<T>(name, true, false, default, null);

        // 属性に書けない型（Vector3 など）の既定値. 使うときに LiteralParser で読む
        public static PortSchema InWithLiteral<T>(string name, string defaultLiteral) => new PortSchema<T>(name, false, false, default, defaultLiteral);
    }

    internal sealed class PortSchema<T> : PortSchema
    {
        readonly bool hasDefault;
        readonly T defaultValue;
        readonly string defaultLiteral;

        public PortSchema(string name, bool isOutput, bool hasDefault, T defaultValue, string defaultLiteral) : base(name, isOutput)
        {
            this.hasDefault = hasDefault;
            this.defaultValue = defaultValue;
            this.defaultLiteral = defaultLiteral;
        }

        internal override SlotType Type => SlotType<T>.Instance;

        internal override Slot CreateDefaultSlot()
        {
            if (hasDefault) return new Slot<T> { Value = defaultValue };
            if (defaultLiteral == null) return null;
            return CreateLiteralSlot(defaultLiteral) ?? throw new KodamaBuildException($"port '{Name}': default \"{defaultLiteral}\" is not a {typeof(T)}");
        }

        internal override Slot CreateLiteralSlot(string text)
        {
            var parser = LiteralParserRegistry.GetParser<T>();
            if (parser == null || !parser.TryParse(text, out var value)) return null;
            return new Slot<T> { Value = value };
        }
    }
}
