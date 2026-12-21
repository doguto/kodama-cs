namespace Kodama
{
    internal interface INumericComparisonOperator
    {
        bool Compare(long left, long right);
        bool Compare(double left, double right);
    }
}
