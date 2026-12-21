namespace Kodama
{
    // Blackboard のキー
    internal sealed class ScriptVariable : ScriptExpression
    {
        public readonly string Name;

        public ScriptVariable(Location location, string name) : base(location)
        {
            Name = name;
        }
    }
}
