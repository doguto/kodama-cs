namespace Kodama
{
    // パラメータを持たない組み込みのデコレータ
    internal enum IrDecoratorKind : byte
    {
        Inverter,
        ForceSuccess,
        ForceFailure,
        KeepRunningUntilFailure,
    }
}
