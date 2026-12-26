#if !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Bench
{
    // run.py が Player を起動する. -engine の1つだけを測り、-output に CSV を書いて終わる. -engine がなければ、基準の計算の時間と名前の一覧を書く
    static class BenchRunner
    {
        static readonly (Case Case, int[] Sizes)[] cases =
        {
            (Case.Leaf, new[] { 1 }),
            (Case.Wide, new[] { 1, 16, 256, 1024 }),
            (Case.Depth, new[] { 1, 16, 64, 200 }),
            (Case.Check, new[] { 1, 16, 64, 200 }),
            (Case.Script, new[] { 1, 16, 64, 256 }),
            (Case.SubTree, new[] { 1, 16, 64, 200 }),
        };

        static readonly List<string> rows = new List<string>();
        static Engine engine;
        static double reference;
        static int unstableCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            // 1 フレームの中で何万 tick も回す. その間に時間が進む時計と進まない時計があるので、どのライブラリでも進まないようにする
            Time.timeScale = 0;

            var isSucceeded = false;
            try
            {
                var core = GetArgument("-core");
                if (core != null) MeasuringThread.Pin(int.Parse(core, CultureInfo.InvariantCulture));

                var name = GetArgument("-engine");
                if (name == null)
                {
                    rows.Add(Reference.MeasureFastest().ToString("R", CultureInfo.InvariantCulture));
                    rows.AddRange(Engine.All.Select(each => each.Name).OrderBy(each => each, StringComparer.Ordinal));
                }
                else
                {
                    engine = Engine.All.Single(each => each.Name == name);
                    reference = double.Parse(GetArgument("-reference"), CultureInfo.InvariantCulture);
                    MeasureCases();
                    MeasureStably(MeasureDelivery);
                    foreach (Rule rule in Enum.GetValues(typeof(Rule)))
                    {
                        MeasureStably(() => MeasureScenario(rule));
                    }
                    MeasureStably(MeasureInstantiate);
                    foreach (var count in new[] { 100, 1000, 10000 })
                    {
                        MeasureStably(() => MeasureCrowd(count, count == 10000 ? 240 : 960));
                    }
                    Write("environment", 1, "unstable", unstableCount);
                }
                File.WriteAllLines(GetArgument("-output"), rows);
                isSucceeded = true;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }
            Application.Quit(isSucceeded ? 0 : 1);
        }

        static string GetArgument(string name)
        {
            var arguments = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(arguments, name);
            return index < 0 ? null : arguments[index + 1];
        }

        static void Write(string group, int size, string metric, double value)
            => rows.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.##}", engine.Name, group, size, metric, value));

        // 前後に測る基準の計算が遅ければ、外乱があったとみて測り直す. ライブラリの結果を見て捨てると偏るので、結果は見ない
        static void MeasureStably(Action measure)
        {
            const int attempts = 5;
            var start = rows.Count;
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                rows.RemoveRange(start, rows.Count - start);
                var wasStable = Reference.IsStable(reference);
                measure();
                if (wasStable && Reference.IsStable(reference)) return;
            }
            unstableCount++;
        }

        static void MeasureCases()
        {
            foreach (var (benchCase, sizes) in cases)
            {
                foreach (var size in sizes)
                {
                    MeasureStably(() => MeasureCase(benchCase, size));
                }
            }
        }

        static void MeasureCase(Case benchCase, int size)
        {
            var tree = engine.Create(benchCase, size);
            if (tree == null) return;

            var group = benchCase.ToString().ToLowerInvariant();
            Write(group, size, "ns", Measurement.MeasureTick(tree));
            Write(group, size, "bytes", Measurement.MeasureTickAllocation(tree, 20000));
            tree.Destroy();
        }

        static void MeasureDelivery()
        {
            const int warmUpTicks = 2000;

            // C++ 版と同じ 20 万 tick. 同じ動きをしたかを、配達した数で確かめる
            var single = engine.CreateDelivery();
            Tick(single, warmUpTicks);
            var sensors = DeliverySensors.Create();
            for (var tick = 0; tick < 200000; tick++)
            {
                if (tick % DeliverySensors.Period == 0) sensors.Update(single, tick / DeliverySensors.Period);
                single.Tick();
            }
            Write("delivery", 1, "delivered", single.Delivered);
            single.Destroy();

            // Windows の時計は 100 ns 刻みで、1 tick ずつは測れない. 同じ状態の 32 体を続けて tick し、32 で割る
            const int copies = 32;
            const int ticks = 20000;
            var trees = new DeliveryTree[copies];
            var treeSensors = new DeliverySensors[copies];
            for (var i = 0; i < copies; i++)
            {
                trees[i] = engine.CreateDelivery();
                treeSensors[i] = DeliverySensors.Create();
                Tick(trees[i], warmUpTicks);
            }

            var samples = new List<double>(ticks);
            void Run()
            {
                for (var tick = 0; tick < ticks; tick++)
                {
                    if (tick % DeliverySensors.Period == 0)
                    {
                        for (var i = 0; i < copies; i++)
                        {
                            treeSensors[i].Update(trees[i], tick / DeliverySensors.Period);
                        }
                    }

                    var startedAt = Stopwatch.GetTimestamp();
                    foreach (var tree in trees)
                    {
                        tree.Tick();
                    }
                    samples.Add(Measurement.ToNanoseconds(Stopwatch.GetTimestamp() - startedAt) / copies);
                }
            }

            Run();
            WriteDistribution("delivery", 1, samples);

            samples.Clear();
            Write("delivery", 1, "bytes", Measurement.MeasureAllocation(Run) / ticks / copies);
            foreach (var tree in trees)
            {
                tree.Destroy();
            }
        }

        // C++ 版の scenarios/run.hpp と同じ進め方. 2000 tick 回してから 20 万 tick を測る.
        // 時間は delivery と同じく、同じ状態の copies 体をまとめて測る
        static void MeasureScenario(Rule rule)
        {
            const int warmUpTicks = 2000;
            const int ticks = 200000;
            const int allocationTicks = 18000;
            const int copies = 32;

            var group = rule.ToString().ToLowerInvariant();
            var robots = new RobotSimulator[copies];
            var trees = new ScenarioTree[copies];
            for (var i = 0; i < copies; i++)
            {
                robots[i] = new RobotSimulator(rule);
                trees[i] = engine.CreateScenario(rule, robots[i]);
                robots[i].Publish(trees[i]);
            }

            var samples = new List<double>(ticks);
            var index = 0;
            void Run(int count)
            {
                for (var end = index + count; index < end; index++)
                {
                    for (var i = 0; i < copies; i++)
                    {
                        robots[i].Step();
                        if (index % DeliverySensors.Period == 0) robots[i].Publish(trees[i]);
                    }

                    var startedAt = Stopwatch.GetTimestamp();
                    foreach (var tree in trees)
                    {
                        tree.Tick();
                    }
                    samples.Add(Measurement.ToNanoseconds(Stopwatch.GetTimestamp() - startedAt) / copies);
                }
            }

            Run(warmUpTicks);
            samples.Clear();
            Run(ticks);
            Write(group, 1, "score", robots[0].Score);
            WriteDistribution(group, 1, samples);

            samples.Clear();
            Write(group, 1, "bytes", Measurement.MeasureAllocation(() => Run(allocationTicks)) / allocationTicks / copies);
            foreach (var tree in trees)
            {
                tree.Destroy();
            }
        }

        // 配達ロボットを 1 体作る時間と確保量
        static void MeasureInstantiate()
        {
            const int count = 1000;
            var trees = new DeliveryTree[count];
            void Create()
            {
                for (var i = 0; i < count; i++)
                {
                    trees[i] = engine.CreateDelivery();
                }
            }
            void Destroy()
            {
                foreach (var tree in trees)
                {
                    tree.Destroy();
                }
            }

            var samples = new List<double>();
            for (var run = 0; run < 6; run++)
            {
                GC.Collect();
                var startedAt = Stopwatch.GetTimestamp();
                Create();
                var elapsed = Measurement.ToNanoseconds(Stopwatch.GetTimestamp() - startedAt) / count;
                // 1 回目は JIT を含む
                if (run != 0) samples.Add(elapsed);
                Destroy();
            }
            Write("instantiate", 1, "ns", Measurement.Percentile(samples, 0.5));
            Write("instantiate", 1, "bytes", Measurement.MeasureAllocation(Create) / count);
            Destroy();
        }

        // count 体を tick する 1 フレームの時間. 全員が同じ所を動かないよう、240 フレームかけて増やす
        static void MeasureCrowd(int count, int frames)
        {
            const int spread = 240;
            var crowd = engine.CreateCrowd();
            var sensors = new DeliverySensors[count];
            var samples = new List<double>(frames);
            for (var frame = 0; frame < spread + frames; frame++)
            {
                if (frame < spread)
                {
                    for (var i = frame; i < count; i += spread)
                    {
                        sensors[crowd.Trees.Count] = DeliverySensors.Create();
                        crowd.Add();
                    }
                }

                for (var i = 0; i < crowd.Trees.Count; i++)
                {
                    var tick = frame + i;
                    if (tick % DeliverySensors.Period == 0) sensors[i].Update(crowd.Trees[i], tick / DeliverySensors.Period);
                }

                var startedAt = Stopwatch.GetTimestamp();
                crowd.Tick();
                var elapsed = Measurement.ToNanoseconds(Stopwatch.GetTimestamp() - startedAt);
                if (frame >= spread) samples.Add(elapsed);
            }
            WriteDistribution("crowd", count, samples);
            foreach (var tree in crowd.Trees)
            {
                tree.Destroy();
            }
        }

        static void WriteDistribution(string group, int size, List<double> samples)
        {
            SaveSamples($"{group}-{size}", samples);
            Write(group, size, "p50", Measurement.Percentile(samples, 0.5));
            Write(group, size, "p99", Measurement.Percentile(samples, 0.99));
        }

        // 動きは毎回同じなので、run.py が起動をまたいで同じ tick どうしを集計する
        static void SaveSamples(string name, List<double> samples)
        {
            var directory = GetArgument("-samples");
            if (directory == null) return;

            using var writer = new BinaryWriter(File.Create(Path.Combine(directory, name)));
            foreach (var sample in samples)
            {
                writer.Write((float)sample);
            }
        }

        static void Tick(BenchTree tree, int count)
        {
            for (var i = 0; i < count; i++)
            {
                tree.Tick();
            }
        }
    }
}
#endif
