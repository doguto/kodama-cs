namespace Kodama
{
    // variable := value など. Location は変数の位置
    internal sealed class ScriptStatement
    {
        public readonly Location Location;
        public readonly string Variable;
        public readonly ScriptAssignment Assignment;
        public readonly ScriptExpression Value;

        public ScriptStatement(Location location, string variable, ScriptAssignment assignment, ScriptExpression value)
        {
            Location = location;
            Variable = variable;
            Assignment = assignment;
            Value = value;
        }
    }
}
