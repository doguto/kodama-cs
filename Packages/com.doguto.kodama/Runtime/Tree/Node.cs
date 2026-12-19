namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;

        // Tree の中の添字
        internal int Index;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        public abstract NodeResult Tick();

        public virtual NodeResult Next(Status child) => Done(child);

        public virtual void Halt()
        {
        }

        protected static NodeResult Done(Status status) => NodeResult.Done(status);
    }
}
