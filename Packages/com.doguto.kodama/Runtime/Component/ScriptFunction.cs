namespace Kodama
{
    // Optimizer が畳み込むため副作用を持たせないこと
    public abstract class ScriptFunction : ScriptEvaluator<bool>
    {
    }
}
