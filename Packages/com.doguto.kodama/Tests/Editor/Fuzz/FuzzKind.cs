namespace Kodama.Tests
{
    // 名前は XML の要素名と同じ
    enum FuzzKind
    {
        // 葉
        FuzzAction,
        FuzzSyncAction,
        FuzzWriter,
        Script,
        AlwaysSuccess,
        AlwaysFailure,

        // 制御ノード
        Sequence,
        SequenceWithMemory,
        Fallback,
        Parallel,
        ParallelAll,
        IfElse,
        Switch2,

        // デコレータ
        Inverter,
        ForceSuccess,
        ForceFailure,
        Repeat,
        Retry,
        KeepRunningUntilFailure,
        Timeout,
        Delay,
        If,
        While,
    }
}
