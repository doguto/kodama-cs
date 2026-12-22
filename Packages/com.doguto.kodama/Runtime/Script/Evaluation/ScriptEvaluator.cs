namespace Kodama
{
    // 型の決まった評価の木. T は bool・long（int）・double（float）・string.
    // 型による分岐はコンパイルで済ませ、評価中は型を調べず確保もしない
    internal abstract class ScriptEvaluator<T>
    {
        public abstract T Evaluate();
    }
}
