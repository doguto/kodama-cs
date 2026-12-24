#if !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Kodama;
using UnityEngine;
using UnityEngine.Scripting;

namespace PlayerVerification
{
    // Player で起動すると、全組み込みノードと生成コードを動かして確かめ、結果を終了コードにして終わる
    sealed class PlayerVerification : MonoBehaviour
    {
        const int AllocationTicks = 100000;

        static readonly (string TreeId, string Log)[] cases =
        {
            ("Control", "+a -a +b -b +c -c +d -d +e +f -f !e +g -g +h -h"),
            ("Decorator", "+a -a +b -b +c -c +d -d +d -d +e -e +e -e +f -f"),
            ("Time", "+a !a +b -b +c -c"),
            ("Condition", "+a -a +a -a +c -c +d -d +g -g"),
            ("Script", "+a -a"),
            ("Custom", "+b -b +a -a +c !c 23.75TrueRun"),
        };

        bool isFailed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            Application.targetFrameRate = 200;
            new GameObject(nameof(PlayerVerification)).AddComponent<PlayerVerification>();
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += (message, stackTrace, type) =>
            {
                if (type == LogType.Exception) Application.Quit(1);
            };

            var asset = Resources.Load<KodamaTreeAsset>("Verification.kodama");
            foreach (var (treeId, expected) in cases)
            {
                var log = new List<string>();
                var blackboard = new Blackboard();
                var tree = KodamaBuilder.Build(asset, treeId).Instantiate(blackboard, new InjectTable().Add(log));
                var status = tree.Tick();
                for (var frame = 0; frame < 1000 && status == Status.Running; frame++)
                {
                    yield return null;
                    status = tree.Tick();
                }
                Expect(treeId, $"{Status.Success} {expected}", $"{status} {string.Join(" ", log)}");
                if (treeId == "Custom") Expect("Out", new Vector3(0, 0, 4), blackboard.Get<Vector3>("position"));
            }

            var allocationTree = KodamaBuilder.Build(asset, "Allocation").Instantiate(new Blackboard(), new InjectTable());
            Tick(allocationTree, 100);
            GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;

            // 数え方が正しいことも確かめる
            Expect("GC counter", true, MeasureAllocation(() =>
            {
                for (var i = 0; i < AllocationTicks; i++)
                {
                    GC.KeepAlive(new object());
                }
            }) >= AllocationTicks * 16);

            // ヒープの使用量はブロックごとに増えるので、1 tick でも確保があれば 1 byte/tick は超える
            Expect("GC", true, MeasureAllocation(() => Tick(allocationTree, AllocationTicks)) < AllocationTicks);

            Debug.Log(isFailed ? "VERIFICATION FAILED" : "VERIFICATION PASSED");
            Application.Quit(isFailed ? 1 : 0);
        }

        static void Tick(Tree tree, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (tree.Tick() != Status.Running) throw new InvalidOperationException("the tree has finished");
            }
        }

        static long MeasureAllocation(Action action)
        {
            var before = GC.GetTotalMemory(false);
            action();
            return GC.GetTotalMemory(false) - before;
        }

        void Expect<T>(string name, T expected, T actual)
        {
            var isPassed = EqualityComparer<T>.Default.Equals(expected, actual);
            isFailed |= !isPassed;
            Debug.Log(isPassed ? $"ok {name}" : $"NG {name}\n  expected: {expected}\n  actual:   {actual}");
        }
    }
}
#endif
