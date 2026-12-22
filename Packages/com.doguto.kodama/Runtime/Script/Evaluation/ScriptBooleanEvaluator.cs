namespace Kodama
{
    // 型の決まった評価の木. 型による分岐はコンパイルで済ませ、評価中は型を調べず確保もしない
    internal abstract class ScriptBooleanEvaluator
    {
        public abstract bool Evaluate();
    }
}
