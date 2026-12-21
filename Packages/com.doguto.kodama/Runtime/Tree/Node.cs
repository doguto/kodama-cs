namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;
        // Tree が設定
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

        // override したノードだけ、strand に載っている間、毎 tick 先端より先に呼ばれる.
        // Running なら通過. Success / Failure なら上を Halt して外し、その Status で終わる.
        // override するノードは Tick と Next で子に入るか終わるかし、子に入らずに Running で留まらない
        public virtual Status Check() => Status.Running;

        protected static NodeResult Done(Status status) => NodeResult.Done(status);
    }
}
