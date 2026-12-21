namespace Kodama
{
    internal enum ScriptTokenKind : byte
    {
        End,
        Identifier,
        Integer,
        Float,
        String,
        True,
        False,
        Punctuation,
    }
}
