namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;
        internal bool NeedsCheck;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        public abstract NodeResult Tick();

        public virtual NodeResult Next(Status child) => Done(child);

        public virtual void Halt()
        {
        }

        // EnableCheck したノードだけ、strand に載っている間、毎 tick 先端より先に呼ばれる.
        // Running なら通過. Success / Failure なら上を Halt して外し、その Status で終わる
        public virtual Status Check() => Status.Running;

        protected static NodeResult Done(Status status) => NodeResult.Done(status);
    }
}
