namespace Kodama
{
    // Blackboard のキー
    internal sealed class ScriptVariableExpression : ScriptExpression
    {
        public readonly string Name;

        public ScriptVariableExpression(Location location, string name) : base(location)
        {
            Name = name;
        }
    }
}
