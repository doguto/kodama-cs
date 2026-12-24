namespace Kodama.Tests
{
    // If・While・IfElse の条件. Form は書き方の番号
    sealed class FuzzCondition
    {
        public const int FormCount = 11;

        public int Form;
        public int Key;
        public int OtherKey;
        public int Literal;

        public string ToXml() => Form switch
        {
            0 => $"k{Key} &gt; 0",
            1 => $"FuzzGuard(x: k{Key})",
            2 => $"!FuzzGuard(x: k{Key})",
            3 => $"FuzzGuard(x: k{Key}) || k{OtherKey} &gt; 0",
            4 => $"k{OtherKey} &gt; 0 &amp;&amp; FuzzGuard(x: k{Key})",
            5 => "true",
            6 => "1 &gt; 2",
            7 => $"FuzzGuard(x: {Literal})",
            8 => $"2 &gt; 1 &amp;&amp; FuzzGuard(x: k{Key})",
            9 => $"k{Key} &gt; 7 / 2 - 4 || false",
            _ => $"!!FuzzGuard(x: k{Key})",
        };

        public bool Evaluate(int[] values, FuzzRecorder recorder) => Form switch
        {
            0 => values[Key] > 0,
            1 => recorder.Guard(values[Key]),
            2 => !recorder.Guard(values[Key]),
            3 => recorder.Guard(values[Key]) || values[OtherKey] > 0,
            4 => values[OtherKey] > 0 && recorder.Guard(values[Key]),
            5 => true,
            6 => false,
            7 => recorder.Guard(Literal),
            8 => recorder.Guard(values[Key]),
            9 => values[Key] > -1,
            _ => recorder.Guard(values[Key]),
        };
    }
}
