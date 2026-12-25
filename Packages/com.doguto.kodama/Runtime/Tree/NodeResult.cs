namespace Kodama
{
    // Status と同じ値なので、(NodeResult)status で変換できる. 負の値は子に入ることを表し、~result が子の番号
    public enum NodeResult
    {
        Running = Status.Running,
        Success = Status.Success,
        Failure = Status.Failure,
    }
}
