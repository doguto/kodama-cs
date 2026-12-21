namespace Kodama
{
    // 整数の 0 除算は 0. long.MinValue / -1 は例外になるので、-1 は符号反転にする（long.MinValue のまま）
    internal readonly struct DivideOperator : IIntegerOperator, IFloatOperator
    {
        public long Apply(long left, long right)
        {
            if (right == 0) return 0;
            if (right == -1) return unchecked(-left);
            return left / right;
        }

        public double Apply(double left, double right) => left / right;
    }
}
