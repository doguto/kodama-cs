namespace Kodama
{
    // strand に積まれて実行されるもの. ユーザーは直接継承せず、ActionNode・SyncActionNode・DecoratorNode・ControlNode を継承する.
    // フックは基底ごとに違うので、strand が呼ぶ入口は internal にして、各基底がフックへつなぐ
    public abstract class Node : KodamaComponent
    {
        // TickCore するとこの tick の Action の枠を使う
        internal readonly bool UsesActionSlot;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        // 積んだ直後と、子を積まずに Running を返したあと先端として再開するときに呼ばれる
        internal abstract NodeResult TickCore();

        // 積んだ子が終わったときに呼ばれる
        internal virtual NodeResult NextCore(Status child) => NodeResult.Done(child);

        // 終わる前に strand から外されるときに呼ばれる. 入る前の状態に戻す
        internal virtual void HaltCore()
        {
        }
    }
}
