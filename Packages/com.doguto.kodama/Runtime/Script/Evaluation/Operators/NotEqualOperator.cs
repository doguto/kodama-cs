namespace Kodama
{
    internal readonly struct NotEqualOperator : INumericComparisonOperator, IEqualityOperator
    {
        public bool Compare(long left, long right) => left != right;

        public bool Compare(double left, double right) => left != right;

        public bool Compare(bool left, bool right) => left != right;

        public bool Compare(string left, string right) => left != right;
    }
}
