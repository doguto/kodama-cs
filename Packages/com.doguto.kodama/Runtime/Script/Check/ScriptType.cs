namespace Kodama
{
    // Unknown は推論でまだ決まっていない型
    internal enum ScriptType : byte
    {
        Unknown,
        Integer,
        Float,
        Boolean,
        String,
    }
}
