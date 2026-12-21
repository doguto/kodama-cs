namespace Kodama
{
    // 0 と -1 で割った余りは 0. long.MinValue % -1 は例外になるため -1 も分ける
    internal readonly struct ModuloOperator : IIntegerOperator
    {
        public long Apply(long left, long right) => right == 0 || right == -1 ? 0 : left % right;
    }
}
