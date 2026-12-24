using System.Collections;
using System.Text.RegularExpressions;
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
            Object.DestroyImmediate(asset);
            Object.DestroyImmediate(gameObject);
        }

        [UnityTest]
        public IEnumerator TicksOncePerFrame()
        {
            runner.Injects = new Object[] { probe };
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
        public IEnumerator InjectsValuesAddedFromCode()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;
            Assert.That(probe.Ticks, Is.GreaterThan(0));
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

        [UnityTest]
        public IEnumerator HaltsWhenDestroyed()
        {
            runner.InjectTable.Add(probe);
            gameObject.SetActive(true);
            yield return null;
            Object.DestroyImmediate(runner);
            Assert.That(probe.Halts, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ReportsEmptyInjects()
        {
            runner.Injects = new Object[] { null };
            LogAssert.Expect(LogType.Exception, new Regex("runner: Injects has an empty element"));
            gameObject.SetActive(true);
            yield return null;
        }
    }
}
