namespace Kodama
{
    // 型の決まった評価の木. T は bool・long（int）・double（float）・string.
    // 型による分岐はコンパイルで済ませ、評価中は型を調べず確保もしない
    // ScriptFunction を式の中にそのまま置けるよう KodamaComponent から派生する. 間に包むノードを挟むと、評価のたびに仮想呼び出しが 1 段増える
    public abstract class ScriptEvaluator<T> : KodamaComponent
    {
        private protected ScriptEvaluator()
        {
        }

        public abstract T Evaluate();
    }
}
