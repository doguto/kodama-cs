namespace Kodama
{
    internal readonly struct SubtractOperator : IIntegerOperator, IFloatOperator
    {
        public long Apply(long left, long right) => unchecked(left - right);

        public double Apply(double left, double right) => left - right;
    }
}
