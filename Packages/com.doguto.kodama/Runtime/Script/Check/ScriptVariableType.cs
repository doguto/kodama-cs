namespace Kodama
{
    internal struct ScriptVariableType
    {
        public ScriptType Type;

        // <Variable> やポートで外から決まっている型. 推論で変えない
        public bool Fixed;

        public ScriptVariableType(ScriptType type, bool @fixed)
        {
            Type = type;
            Fixed = @fixed;
        }
    }
}
