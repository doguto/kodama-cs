namespace Kodama.Editor
{
    internal enum GraphPortKind
    {
        Value,

        // GraphPort.Choices から選ぶ
        Choice,

        // 属性 if の式
        Condition,

        // Script の属性 code
        Statements,
    }
}
