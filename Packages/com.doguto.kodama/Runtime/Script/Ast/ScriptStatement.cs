namespace Kodama
{
    internal sealed class ScriptStatement
    {
        public string Variable;
        public Location Location;
        public ScriptAssignment Assignment;
        public ScriptExpression Value;
    }
}
