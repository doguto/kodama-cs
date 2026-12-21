namespace Kodama
{
    internal readonly struct GreaterOperator : INumericComparisonOperator
    {
        public bool Compare(long left, long right) => left > right;

        public bool Compare(double left, double right) => left > right;
    }
}
