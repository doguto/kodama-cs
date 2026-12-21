namespace Kodama
{
    internal enum ScriptOperation : byte
    {
        Literal,
        Variable,
        Negate,
        Not,
        Multiply,
        Divide,
        Modulo,
        Add,
        Subtract,
        Less,
        LessEqual,
        Greater,
        GreaterEqual,
        Equal,
        NotEqual,
        And,
        Or,
        Conditional,

        // ScriptFunction の呼び出し. Text が名前で、引数は Arguments
        Call,
    }
}
