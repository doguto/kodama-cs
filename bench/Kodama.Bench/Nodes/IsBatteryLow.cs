namespace Kodama.Bench
{
    [KodamaNode("IsBatteryLow")]
    sealed partial class IsBatteryLow : ScriptFunction
    {
        [Port] In<long> battery;
        [Port] In<long> threshold;

        public override bool Evaluate() => battery.Value < threshold.Value;
    }
}
