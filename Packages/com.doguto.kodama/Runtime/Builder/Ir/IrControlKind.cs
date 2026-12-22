namespace Kodama
{
    // パラメータを持たない組み込みの制御ノード
    internal enum IrControlKind : byte
    {
        Sequence,
        SequenceWithMemory,
        Fallback,
    }
}
