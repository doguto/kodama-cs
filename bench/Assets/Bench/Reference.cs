using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Bench
{
    // どのライブラリとも関係のない決まった計算. かかる時間の変化で、クロックの低下やほかのプロセスの影響を見つける
    static class Reference
    {
        const double Tolerance = 1.03;

        static readonly int[] values = new int[4096];
        static int sink;

        public static double MeasureFastest()
        {
            var fastest = double.MaxValue;
            for (var i = 0; i < 200; i++)
            {
                fastest = Math.Min(fastest, Measure());
            }
            return fastest;
        }

        public static bool IsStable(double reference) => Measure() <= reference * Tolerance;

        static double Measure()
        {
            var samples = new List<double>();
            for (var i = 0; i < 9; i++)
            {
                var startedAt = Stopwatch.GetTimestamp();
                Compute();
                samples.Add(Measurement.ToNanoseconds(Stopwatch.GetTimestamp() - startedAt));
            }
            return Measurement.Percentile(samples, 0.5);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Compute()
        {
            var array = values;
            var sum = sink;
            for (var round = 0; round < 100; round++)
            {
                for (var i = 0; i < array.Length; i++)
                {
                    var value = array[i] * 31 + round;
                    array[i] = value;
                    sum += (value & 1) == 0 ? value : i;
                }
            }
            sink = sum;
        }
    }
}
