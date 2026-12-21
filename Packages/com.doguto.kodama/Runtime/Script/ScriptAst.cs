using System.Collections.Generic;

namespace Kodama
{
    internal enum ScriptType : byte
    {
        Unknown,
        Integer,
        Float,
        Boolean,
        String,
    }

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

    // Call の引数 1 つ. ポートの属性と同じく、キーかリテラル
    internal sealed class ScriptCallArgument
    {
        public string Port;
        public bool IsKey;

        // キーの名前、またはリテラルを書かれたままの文字列
        public string Text;

        public Location Location;
    }

    internal sealed class ScriptExpression
    {
        public ScriptOperation Operation;
        public Location Location;

        // Literal の型と値
        public ScriptType LiteralType;
        public long Integer;
        public double Number;
        public bool Boolean;

        // 文字列リテラル、変数名（Blackboard のキー）、または呼び出す ScriptFunction の名前
        public string Text;

        public ScriptExpression[] Children;
        public List<ScriptCallArgument> Arguments;
    }

    internal enum ScriptAssignment : byte
    {
        Set,
        Add,
        Subtract,
        Multiply,
        Divide,
    }

    internal sealed class ScriptStatement
    {
        public string Variable;
        public Location Location;
        public ScriptAssignment Assignment;
        public ScriptExpression Value;
    }
}
