using System;
using System.Diagnostics;
using System.IO;

namespace Kodama.Bench
{
    // C++ 版の bench/ と同じツリーを同じ方法で測り、CSV を標準出力に書く.
    // 引数でグループを指定したら、そのグループだけを測る（例: shooter match）
    static class Program
    {
        const int WarmupTicks = 2000;
        const int Ticks = 200000;
        const int SensorPeriod = 10;

        static string[] groups;

        static void Main(string[] args)
        {
            groups = args;
            // Unity では起動時に呼ばれる
            Generated.KodamaRegistration.Register();

            Console.WriteLine("group,label,n,engine,ns,allocated_bytes");
            MeasureOperation("leaf", "Leaf", 0, OperationTrees.Leaf(), true);
            foreach (var count in new[] { 1, 16, 256, 1024 })
            {
                MeasureOperation("wide", "Sequence", count, OperationTrees.Wide(count), true);
            }
            // 入れ子そのもののコストを見るので、最適化は切る
            foreach (var depth in new[] { 1, 16, 64, 200 })
            {
                MeasureOperation("depth", "Sequence", depth, OperationTrees.Depth(depth), false);
            }
            foreach (var depth in new[] { 1, 16, 64, 200 })
            {
                MeasureOperation("depth", "Check", depth, OperationTrees.Check(depth), false);
            }
            foreach (var count in new[] { 1, 16, 64, 256 })
            {
                MeasureOperation("script", "Sequence", count, OperationTrees.Script(count), true);
                MeasureOperation("script", "Sequence", count, OperationTrees.Script(count), false);
            }
            foreach (var depth in new[] { 1, 16, 64, 200 })
            {
                MeasureOperation("subtree", "Nest", depth, OperationTrees.SubTree(depth), true);
                MeasureOperation("subtree", "Nest", depth, OperationTrees.SubTree(depth), false);
            }

            if (IsSelected("delivery")) MeasureDelivery();
            foreach (Rule rule in Enum.GetValues(typeof(Rule)))
            {
                if (!IsSelected(rule.ToString().ToLowerInvariant())) continue;
                MeasureContest(rule, true);
                MeasureContest(rule, false);
            }
        }

        static bool IsSelected(string group) => groups.Length == 0 || Array.IndexOf(groups, group) >= 0;

        static TreeTemplate Build(string text, string name, string treeId, bool optimized)
        {
            var tree = new Analyzer(true).Analyze(new[] { XmlParser.Parse(text, name) }, treeId);
            if (optimized) Optimizer.Optimize(tree);
            return Generator.Generate(tree);
        }

        // 終わったら次の tick に最初から始める. どのツリーも 1 tick で終わるか、終わらないかのどちらか
        static void TickMany(Tree tree, long count)
        {
            for (var i = 0L; i < count; i++)
            {
                if (tree.Tick() != Status.Running) tree.Reset();
            }
        }

        // 1 tick の時間. 約 0.15 秒になる回数を 5 回測った中央値
        static void MeasureOperation(string group, string label, int size, string text, bool optimized)
        {
            if (!IsSelected(group)) return;
            var tree = Build(text, group, "Main", optimized).Instantiate(new Blackboard(), new InjectTable());

            // JIT が最適化したコードに切り替わるまで回す
            var stopwatch = Stopwatch.StartNew();
            var warmupCount = 0L;
            while (stopwatch.ElapsedMilliseconds < 500)
            {
                TickMany(tree, 100);
                warmupCount += 100;
            }
            var count = Math.Max(1, (long)(warmupCount * 0.15 / stopwatch.Elapsed.TotalSeconds));

            var nanoseconds = new double[5];
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread();
            for (var run = 0; run < nanoseconds.Length; run++)
            {
                var startedAt = Stopwatch.GetTimestamp();
                TickMany(tree, count);
                nanoseconds[run] = GetNanoseconds(startedAt) / count;
            }
            allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBytes;
            Array.Sort(nanoseconds);
            WriteRow(group, label, size, optimized, nanoseconds[nanoseconds.Length / 2], (double)allocatedBytes / (nanoseconds.Length * count));
        }

        static void MeasureDelivery()
        {
            var blackboard = new Blackboard();
            var tree = Load("delivery", true).Instantiate(blackboard, new InjectTable());
            var delivery = new Delivery(blackboard);
            for (var i = 0; i < WarmupTicks; i++)
            {
                tree.Tick();
            }

            var nanoseconds = new double[Ticks];
            var allocatedBytes = 0L;
            for (var i = 0; i < Ticks; i++)
            {
                if (i % SensorPeriod == 0) delivery.Update(i / SensorPeriod);
                nanoseconds[i] = MeasureTick(tree, ref allocatedBytes);
            }

            // C++ 版と同じ動きかを、配達した数で確かめる
            Console.Error.WriteLine($"delivery: delivered {blackboard.Get<long>("delivered")}");
            WriteLatency("delivery", true, nanoseconds, allocatedBytes);
        }

        static void MeasureContest(Rule rule, bool optimized)
        {
            var name = rule.ToString().ToLowerInvariant();
            var robot = new Robot(rule);
            var blackboard = new Blackboard();
            var tree = Load(name, optimized).Instantiate(blackboard, new InjectTable().Add(robot));

            var nanoseconds = new double[Ticks];
            var allocatedBytes = 0L;
            robot.Publish(blackboard);
            for (var i = -WarmupTicks; i < Ticks; i++)
            {
                robot.Step();
                if (i % SensorPeriod == 0) robot.Publish(blackboard);
                if (i < 0) tree.Tick();
                else nanoseconds[i] = MeasureTick(tree, ref allocatedBytes);
            }

            // C++ 版と同じ動きかを、得点で確かめる
            Console.Error.WriteLine($"{name}: scored {robot.Score}");
            WriteLatency(name, optimized, nanoseconds, allocatedBytes);
        }

        static TreeTemplate Load(string name, bool optimized)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "trees", name + ".xml");
            return Build(File.ReadAllText(path), path, char.ToUpperInvariant(name[0]) + name.Substring(1), optimized);
        }

        static double MeasureTick(Tree tree, ref long allocatedBytes)
        {
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var startedAt = Stopwatch.GetTimestamp();
            tree.Tick();
            var nanoseconds = GetNanoseconds(startedAt);
            allocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            return nanoseconds;
        }

        static double GetNanoseconds(long startedAt) => (Stopwatch.GetTimestamp() - startedAt) * 1e9 / Stopwatch.Frequency;

        static void WriteLatency(string group, bool optimized, double[] nanoseconds, long allocatedBytes)
        {
            Array.Sort(nanoseconds);
            var sum = 0.0;
            foreach (var value in nanoseconds)
            {
                sum += value;
            }
            var bytes = (double)allocatedBytes / nanoseconds.Length;
            WriteRow(group, "mean", 0, optimized, sum / nanoseconds.Length, bytes);
            WriteRow(group, "p50", 0, optimized, nanoseconds[nanoseconds.Length / 2], bytes);
            WriteRow(group, "p99", 0, optimized, nanoseconds[(int)(nanoseconds.Length * 0.99)], bytes);
            WriteRow(group, "p99.9", 0, optimized, nanoseconds[(int)(nanoseconds.Length * 0.999)], bytes);
            WriteRow(group, "max", 0, optimized, nanoseconds[nanoseconds.Length - 1], bytes);
        }

        static void WriteRow(string group, string label, int size, bool optimized, double nanoseconds, double allocatedBytes)
        {
            var engine = optimized ? "kodama_cs" : "kodama_cs_unoptimized";
            Console.WriteLine($"{group},{label},{size},{engine},{nanoseconds:F1},{allocatedBytes:F2}");
        }
    }
}
