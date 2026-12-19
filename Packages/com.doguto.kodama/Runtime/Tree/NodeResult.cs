namespace Kodama
{
    // NextChild があればその子を積む. 無ければ、Status が Running ならこの tick を終え、Success / Failure なら自分が終わった
    public readonly struct NodeResult
    {
        internal const int NoChild = -1;

        internal readonly Status Status;
        internal readonly int NextChild;

        NodeResult(Status status, int nextChild)
        {
            Status = status;
            NextChild = nextChild;
        }

        internal static NodeResult Done(Status status) => new NodeResult(status, NoChild);
        internal static NodeResult Stay() => new NodeResult(Status.Running, NoChild);
        internal static NodeResult EnterChild(int child) => new NodeResult(Status.Running, child);
    }
}
