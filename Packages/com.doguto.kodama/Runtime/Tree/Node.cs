namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        // 積んだ直後と、子を積まずに Running を返したあと先端として再開するときに呼ばれる
        public abstract NodeResult Tick();

        public virtual NodeResult Next(Status child) => Done(child);

        // 終わる前に strand から外されるときに呼ばれる
        public virtual void Halt()
        {
        }

        protected static NodeResult Done(Status status) => NodeResult.Done(status);
    }
}
