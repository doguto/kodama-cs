namespace Kodama
{
    internal readonly struct LessEqualOperator : INumericComparisonOperator
    {
        public bool Compare(long left, long right) => left <= right;

        public bool Compare(double left, double right) => left <= right;
    }
}
