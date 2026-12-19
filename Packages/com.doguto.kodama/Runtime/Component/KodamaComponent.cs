namespace Kodama
{
    // ノードと ScriptFunction の基底. ポートと [Inject] を持つ
    public abstract class KodamaComponent
    {
        // Source Generator が生成する
        protected virtual void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
        }

        // Instantiate 時に 1 回
        internal void Bind(Slot[] slots, InjectTable injectTable) => Bind(new PortBinder(slots), injectTable);
    }
}
