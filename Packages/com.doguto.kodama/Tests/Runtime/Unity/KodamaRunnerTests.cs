using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kodama.Tests
{
    public class KodamaRunnerTests
    {
        GameObject gameObject;
        KodamaRunner runner;
        RunnerProbe probe;
        KodamaTreeAsset asset;

        // 値を入れ終わるまで無効にしておく
        [SetUp]
        public void SetUp()
        {
            ComponentRegistry.Add("RunnerAction", ComponentCategory.Action, RunnerAction.KodamaPorts, () => new RunnerAction());
            gameObject = new GameObject("runner");
            gameObject.SetActive(false);
            probe = gameObject.AddComponent<RunnerProbe>();
            runner = gameObject.AddComponent<KodamaRunner>();
            asset = ScriptableObject.CreateInstance<KodamaTreeAsset>();
            asset.Path = "t.xml";
            asset.Text = "<Kodama><Tree id='A'><RunnerAction/></Tree></Kodama>";
            runner.Asset = asset;
            runner.TreeId = "A";
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1;
            Object.DestroyImmediate(asset);
            Object.DestroyImmediate(gameObject);
        }

        [UnityTest]
        public IEnumerator TicksOncePerFrame()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;

            var ticks = probe.Ticks;
            Assert.That(ticks, Is.GreaterThan(0));
            yield return null;
            yield return null;
            Assert.That(probe.Ticks, Is.EqualTo(ticks + 2));
            Assert.That(probe.Starts, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator StopsWhenTheTreeFinishes()
        {
            probe.Result = Status.Success;
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;
            yield return null;
            yield return null;
            Assert.That(probe.Ticks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HaltsWhileDisabledAndRestartsWhenEnabled()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;

            gameObject.SetActive(false);
            var ticks = probe.Ticks;
            Assert.That(probe.Halts, Is.EqualTo(1));
            yield return null;
            Assert.That(probe.Ticks, Is.EqualTo(ticks));

            gameObject.SetActive(true);
            yield return null;
            Assert.That(probe.Starts, Is.EqualTo(2));
            Assert.That(probe.Ticks, Is.GreaterThan(ticks));
        }

        static readonly bool[] bools = { false, true };

        // timeScale が 0 の間、Time.timeAsDouble は進まず、Time.unscaledTimeAsDouble だけが進む
        [UnityTest]
        public IEnumerator IgnoresTimeScaleOnlyWhenSpecified([ValueSource(nameof(bools))] bool ignoreTimeScale)
        {
            asset.Text = "<Kodama><Tree id='A'><Sequence><Sleep milliseconds='50'/><RunnerAction/></Sequence></Tree></Kodama>";
            runner.IgnoreTimeScale = ignoreTimeScale;
            runner.InjectTable.Add(probe);
            Time.timeScale = 0;
            yield return null;
            gameObject.SetActive(true);
            yield return null;

            var end = Time.unscaledTimeAsDouble + 0.1;
            while (Time.unscaledTimeAsDouble < end)
            {
                yield return null;
            }
            yield return null;

            Assert.That(probe.Starts, Is.EqualTo(ignoreTimeScale ? 1 : 0));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ReloadsTheTreeWithTheSameBlackboard()
        {
            runner.InjectTable.Add(probe);
            runner.Blackboard.Set("x", 1L);
            gameObject.SetActive(true);
            yield return null;

            asset.Text = "<Kodama><Tree id='A'><Variable name='x' type='int'/><Sequence><Script code='x := x + 1'/><RunnerAction/></Sequence></Tree></Kodama>";
            asset.Templates.Clear();
            runner.Reload();
            Assert.That(probe.Halts, Is.EqualTo(1));

            yield return null;
            yield return null;
            Assert.That(probe.Starts, Is.EqualTo(2));
            Assert.That(runner.Blackboard.Get<long>("x"), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator KeepsThePreviousTreeWhenReloadFails()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;

            asset.Text = "<Kodama><Tree id='A'><NoSuchNode/></Tree></Kodama>";
            asset.Templates.Clear();
            Assert.Throws<KodamaBuildException>(() => runner.Reload());

            var ticks = probe.Ticks;
            yield return null;
            Assert.That(probe.Ticks, Is.GreaterThan(ticks));
            Assert.That(probe.Halts, Is.EqualTo(0));
        }
#endif

        [UnityTest]
        public IEnumerator HaltsWhenDestroyed()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;
            Object.DestroyImmediate(runner);
            Assert.That(probe.Halts, Is.EqualTo(1));
        }
    }
}
