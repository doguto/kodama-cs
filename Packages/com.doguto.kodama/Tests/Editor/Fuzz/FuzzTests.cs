using System;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    // ランダムなツリーを参照実装と並べて動かし、呼び出しの順と根の結果が一致することを確かめる
    public class FuzzTests
    {
        const int SeedCount = 3000;
        const int Depth = 6;
        const int TickCount = 60;

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("FuzzAction", ComponentCategory.Action, FuzzAction.KodamaPorts, () => new FuzzAction());
            ComponentRegistry.Add("FuzzSyncAction", ComponentCategory.SyncAction, FuzzSyncAction.KodamaPorts, () => new FuzzSyncAction());
            ComponentRegistry.Add("FuzzWriter", ComponentCategory.Action, FuzzWriter.KodamaPorts, () => new FuzzWriter());
            ComponentRegistry.Add("FuzzGuard", ComponentCategory.ScriptFunction, FuzzGuard.KodamaPorts, () => new FuzzGuard());
        }

        [Test]
        public void MatchesTheReference([Values] bool optimized)
        {
            var variables = string.Concat(Enumerable.Range(0, FuzzTreeGenerator.KeyCount).Select(key => $"<Variable name='k{key}' type='int'/>"));
            for (var seed = 0; seed < SeedCount; seed++)
            {
                var root = new FuzzTreeGenerator(seed).Generate(Depth);
                var xml = $"<Kodama><Tree id='M'>{variables}{root.ToXml()}</Tree></Kodama>";
                var irTree = new Analyzer(true).Analyze(new[] { XmlParser.Parse(xml, "t.xml") }, "M");
                if (optimized) Optimizer.Optimize(irTree);

                var values = new int[FuzzTreeGenerator.KeyCount];
                var expected = new FuzzRecorder();
                var reference = new ReferenceNode(root, values, expected, optimized);

                var blackboard = new Blackboard();
                var actual = new FuzzRecorder();
                var tree = Generator.Generate(irTree).Instantiate(blackboard, new InjectTable().Add(actual));

                // 途中で外からキーを書き換え、半分の seed では 1 度止める
                var random = new Random(seed);
                var haltTick = random.Next(2) == 0 ? TickCount / 2 : -1;
                for (var tick = 0; tick < TickCount; tick++)
                {
                    if (random.Next(3) == 0)
                    {
                        var key = random.Next(values.Length);
                        values[key] = random.Next(-1, 2);

                        // ポートにつながれば int、式だけが使うなら long
                        if (irTree.Keys["k" + key].Type == SlotType<int>.Instance) blackboard.Set("k" + key, values[key]);
                        else blackboard.Set("k" + key, (long)values[key]);
                    }

                    var actionUsed = false;
                    expected.Log.Append(reference.Tick(ref actionUsed)).Append('\n');

                    // 参照実装は、終わると次の tick に最初から始める
                    if (!tree.IsRunning) tree.Reset();
                    actual.Log.Append(tree.Tick()).Append('\n');

                    if (tick != haltTick) continue;
                    reference.Halt();
                    tree.Halt();
                }

                Assert.That(actual.Log.ToString(), Is.EqualTo(expected.Log.ToString()), $"seed {seed}: {xml}");
            }
        }
    }
}
