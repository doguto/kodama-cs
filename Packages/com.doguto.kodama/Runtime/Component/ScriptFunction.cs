namespace Kodama
{
    // スクリプト（If・While の式など）の中で関数として呼ぶもの. ノードではないので strand には積まれない.
    // 副作用を持たせない（Optimizer が畳み込むため）
    public abstract class ScriptFunction : KodamaComponent
    {
        public abstract bool Evaluate();
    }
}
