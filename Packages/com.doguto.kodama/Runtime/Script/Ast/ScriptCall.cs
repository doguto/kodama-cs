namespace Kodama
{
    // ScriptFunction の呼び出し
    internal sealed class ScriptCall : ScriptExpression
    {
        public readonly string Name;
        public readonly ScriptCallArgument[] Arguments;

        public ScriptCall(Location location, string name, ScriptCallArgument[] arguments) : base(location)
        {
            Name = name;
            Arguments = arguments;
        }
    }
}
