namespace Kodama
{
    // 副作用を持たせない（Optimizer が畳み込むため）
    public abstract class ScriptFunction : KodamaComponent
    {
        public abstract bool Evaluate();
    }
}
