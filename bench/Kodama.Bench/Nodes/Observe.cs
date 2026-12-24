namespace Kodama.Bench
{
    // 入力を毎 tick 読み、Running を返し続ける
    [KodamaNode("Observe")]
    sealed partial class Observe : ActionNode
    {
        public static long Sum;

        [Port] In<long> value;

        protected override Status OnTick()
        {
            Sum += value.Value;
            return Status.Running;
        }
    }
}
