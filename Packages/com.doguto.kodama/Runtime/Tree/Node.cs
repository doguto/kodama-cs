using System.Diagnostics;

namespace Kodama
{
    public abstract class Node : KodamaComponent
    {
        internal readonly bool UsesActionSlot;
        internal bool NeedCheck;

        // Check の結果が、WatchedVersion が進むまで変わらない
        internal bool CanSkipCheck;

        private protected Node(bool usesActionSlot)
        {
            UsesActionSlot = usesActionSlot;
        }

        public abstract NodeResult Tick();

        public virtual NodeResult Next(Status child) => (NodeResult)child;

        public virtual void Halt()
        {
        }

        // override したノード（Tree がリフレクションで判定）だけ、毎 tick 先端より先に呼ばれる. Running 以外なら上を Halt して終わる.
        // override したら、子に入らずに Running で留まらないこと
        public virtual Status Check() => Status.Running;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 実行中のツリーの表示が読む. 要素名と位置は Generator が、残りは tick するものが書く
        internal string Name;
        internal Location Location;
        internal Status LastStatus;

        // 入った順の番号. 親より小さければ、親がやり直してからはまだ入っていない
        internal long EnteredOrder;
        static long lastOrder;
#endif

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        internal void RecordEnter()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            EnteredOrder = ++lastOrder;
            LastStatus = Status.Running;
#endif
        }

        // 外されたノードは Idle
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        internal void RecordExit(Status status)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            LastStatus = status;
#endif
        }
    }
}
