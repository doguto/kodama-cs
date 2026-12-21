namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;
        internal bool NeedCheck;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        public abstract NodeResult Tick();

        public virtual NodeResult Next(Status child) => Done(child);

        public virtual void Halt()
        {
        }

        // override したノード（Tree がリフレクションで判定）だけ、毎 tick 先端より先に呼ばれる. Running 以外なら上を Halt して終わる.
        // override したら、子に入らずに Running で留まらないこと
        public virtual Status Check() => Status.Running;

        protected static NodeResult Done(Status status) => NodeResult.Done(status);

        // Tree ができたあとに1回. 子ごとに strand を持つ Parallel が使う
        internal virtual void Attach(Tree tree)
        {
        }
    }
}
