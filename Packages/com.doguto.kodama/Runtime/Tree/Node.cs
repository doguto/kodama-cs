namespace Kodama
{
    // strand に積まれて実行されるもの. ユーザーは直接継承せず、ActionNode・SyncActionNode・DecoratorNode・ControlNode を継承する
    public abstract class Node : KodamaComponent
    {
        // Tick するとこの tick の Action の枠を使う
        internal readonly bool UsesActionSlot;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        // 積んだ直後と、子を積まずに Running を返したあと先端として再開するときに呼ばれる
        public abstract NodeResult Tick();

        // 積んだ子が終わったときに呼ばれる
        public virtual NodeResult Next(Status child) => Done(child);

        // 終わる前に strand から外されるときに呼ばれる. 入る前の状態に戻す
        public virtual void Halt()
        {
        }

        protected static NodeResult Done(Status status) => NodeResult.Done(status);
    }
}
