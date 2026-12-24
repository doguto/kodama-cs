namespace Kodama
{
    // パラメータを持たない組み込みの制御ノード
    internal enum IrControlKind : byte
    {
        Sequence,
        SequenceWithMemory,
        Fallback,

        // 最適化でまとめた、すぐ終わる子だけのもの. XML には書けない
        SyncSequence,
        SyncFallback,
    }
}
