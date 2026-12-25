using System;

namespace Kodama.Editor
{
    // グラフで編集する属性 1 つ. 値は持たない
    internal sealed class GraphPort
    {
        public readonly string Name;
        public readonly GraphPortKind Kind;
        public string[] Choices = Array.Empty<string>();

        // 書かなかったときの値. 分からないか、必須なら空
        public string Default = "";
        public bool IsRequired;
        public bool CanBeLiteral = true;
        public bool CanBeKey;

        // 登録したポートだけにある. 値がこの型で読めるかを調べる
        public SlotType Type;

        public GraphPort(string name, GraphPortKind kind)
        {
            Name = name;
            Kind = kind;
        }

        // text が正しければ null
        public string GetError(string text)
        {
            try
            {
                switch (Kind)
                {
                    case GraphPortKind.Condition:
                        ScriptParser.ParseCondition(text, "", CreatePositions(text));
                        return null;
                    case GraphPortKind.Statements:
                        ScriptParser.ParseStatements(text, "", CreatePositions(text));
                        return null;
                }
            }
            catch (KodamaBuildException exception)
            {
                return exception.Message;
            }

            if (CanBeKey && KeyNotation.IsKey(text)) return null;
            if (!CanBeLiteral) return "an output needs a {key}";
            if (Kind == GraphPortKind.Choice && Array.IndexOf(Choices, text) >= 0) return null;
            if (Type == null || Type.CreateLiteralSlot(text) != null) return null;
            return Type.CanReadLiteral ? $"cannot read '{text}' as {Type.ValueType}" : $"{Type.ValueType} cannot be written as a literal";
        }

        static Location[] CreatePositions(string text)
        {
            var positions = new Location[text.Length];
            for (var i = 0; i < positions.Length; i++)
            {
                positions[i] = new Location("", 1, i + 1);
            }
            return positions;
        }
    }
}
