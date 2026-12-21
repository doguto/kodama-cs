using System.Collections.Generic;

namespace Kodama
{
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
}
