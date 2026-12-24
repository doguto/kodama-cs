namespace Kodama.Bench
{
    [KodamaNode("IsPositive")]
    sealed partial class IsPositive : ScriptFunction
    {
        [Port] In<long> x;

        public override bool Evaluate() => x.Value > 0;
    }
}
