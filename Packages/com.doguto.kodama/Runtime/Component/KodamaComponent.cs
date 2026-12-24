namespace Kodama
{
    // ノードと ScriptFunction の基底. ポートと [KodamaInject] を持つ
    public abstract class KodamaComponent
    {
        internal Context context;

        // コンストラクタの中では使えない
        protected Context Context => context;

        // Source Generator が生成する
        protected virtual void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
        }

        // Instantiate 時に 1 回
        internal void Bind(Slot[] slots, InjectTable injectTable) => Bind(new PortBinder(slots), injectTable);
    }
}
