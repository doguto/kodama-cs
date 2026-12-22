using System.Collections.Generic;

namespace Kodama
{
    internal sealed class IrScript : IrNode
    {
        public readonly List<ScriptStatement> Statements;

        public IrScript(string name, Location location, List<ScriptStatement> statements) : base(name, location)
        {
            Statements = statements;
        }
    }
}
