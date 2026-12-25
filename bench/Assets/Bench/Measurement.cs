using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.Scripting;

namespace Bench
{
    static class Measurement
    {
        const int Runs = 5;
        const double RunSeconds = 0.1;

        public static double ToNanoseconds(long timestamp) => timestamp * 1e9 / Stopwatch.Frequency;

        // 1 回の計測が RunSeconds になる回数を決めてから Runs 回測り、1 tick の時間の中央値を返す
        public static double MeasureTick(BenchTree tree)
        {
            Tick(tree, 100);

            var iterations = 1L;
            while (true)
            {
                var elapsed = Tick(tree, iterations) / 1e9;
                if (elapsed > RunSeconds / 5)
                {
                    iterations = Math.Max(1, (long)(iterations * RunSeconds / elapsed));
                    break;
                }
                iterations *= 4;
            }

            var samples = new List<double>();
            for (var run = 0; run < Runs; run++)
            {
                samples.Add(Tick(tree, iterations) / iterations);
            }
            return Percentile(samples, 0.5);
        }

        // 1 tick で確保するバイト数
        public static double MeasureTickAllocation(BenchTree tree, int ticks) => MeasureAllocation(() => Tick(tree, ticks)) / ticks;

        // Player では確保の回数を数えられないので、GC を止めてヒープの使用量の差を見る.
        // 使用量はブロックごとに増えるため、多く繰り返して割る
        public static double MeasureAllocation(Action action)
        {
            GC.Collect();
            GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
            try
            {
                var before = GC.GetTotalMemory(false);
                action();
                return GC.GetTotalMemory(false) - before;
            }
            finally
            {
                GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
            }
        }

        public static double Percentile(List<double> samples, double fraction)
        {
            samples.Sort();
            return samples[Math.Min(samples.Count - 1, (int)(samples.Count * fraction))];
        }

        static double Tick(BenchTree tree, long count)
        {
            var startedAt = Stopwatch.GetTimestamp();
            for (var i = 0L; i < count; i++)
            {
                tree.Tick();
            }
            return ToNanoseconds(Stopwatch.GetTimestamp() - startedAt);
        }
    }
}
