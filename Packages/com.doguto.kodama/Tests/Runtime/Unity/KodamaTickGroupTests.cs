using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kodama.Tests
{
    public class KodamaTickGroupTests
    {
        GameObject gameObject;
        KodamaTickGroup group;

        // tick した順に入る
        List<string> log;

        [SetUp]
        public void SetUp()
        {
            gameObject = new GameObject("group");
            group = gameObject.AddComponent<KodamaTickGroup>();
            log = new List<string>();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(gameObject);

        // tick のたびに名前を残してから onTick を呼び、Running のままでいるツリー
        Tree CreateTree(string name, Action onTick = null)
        {
            var action = new ScriptedAction
            {
                Behavior = () =>
                {
                    log.Add(name);
                    onTick?.Invoke();
                    return Status.Running;
                },
            };
            return new TestTree(action).Build();
        }

        [UnityTest]
        public IEnumerator TicksInTheOrderAdded()
        {
            group.Add(CreateTree("a"));
            group.Add(CreateTree("b"));
            group.Add(CreateTree("c"));
            yield return null;
            yield return null;
            log.Clear();
            yield return null;
            Assert.That(log, Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [UnityTest]
        public IEnumerator RemovesTreesBetweenFrames()
        {
            var b = CreateTree("b");
            group.Add(CreateTree("a"));
            group.Add(b);
            group.Add(CreateTree("c"));
            yield return null;
            yield return null;

            group.Remove(b);
            log.Clear();
            yield return null;
            Assert.That(log, Is.EqualTo(new[] { "a", "c" }));

            // 外したツリーは、もう一度足せる
            group.Add(b);
            log.Clear();
            yield return null;
            Assert.That(log, Is.EqualTo(new[] { "a", "c", "b" }));
        }

        [UnityTest]
        public IEnumerator IgnoresTreesNotInTheGroup()
        {
            group.Add(CreateTree("a"));
            group.Remove(CreateTree("b"));
            yield return null;
            yield return null;
            Assert.That(log, Has.All.EqualTo("a"));
        }

        // a が、自分と、まだ tick していない c を外す. c はそのフレームから動かない
        [UnityTest]
        public IEnumerator RemovesTreesDuringTheTick()
        {
            Tree a = null;
            Tree c = null;
            a = CreateTree("a", () =>
            {
                group.Remove(a);
                group.Remove(c);
            });
            c = CreateTree("c");
            var removedFirst = CreateTree("x");
            group.Add(removedFirst);
            group.Add(a);
            group.Add(CreateTree("b"));
            group.Add(c);
            group.Add(CreateTree("d"));
            group.Remove(removedFirst);
            yield return null;
            yield return null;
            yield return null;

            Assert.That(log.GetRange(0, 5), Is.EqualTo(new[] { "a", "b", "d", "b", "d" }));
        }

        [UnityTest]
        public IEnumerator TicksTreesAddedDuringTheTickFromTheNextFrame()
        {
            var isAdded = false;
            group.Add(CreateTree("a", () =>
            {
                if (isAdded) return;
                isAdded = true;
                group.Add(CreateTree("b"));
            }));
            yield return null;
            yield return null;
            yield return null;
            Assert.That(log.GetRange(0, 3), Is.EqualTo(new[] { "a", "a", "b" }));
        }

        [UnityTest]
        public IEnumerator KeepsTickingTheOthersWhenOneThrows()
        {
            var isThrown = false;
            group.Add(CreateTree("a", () =>
            {
                if (isThrown) return;
                isThrown = true;
                throw new InvalidOperationException("broken node");
            }));
            group.Add(CreateTree("b"));
            LogAssert.Expect(LogType.Exception, new Regex("broken node"));
            yield return null;
            yield return null;
            Assert.That(log.GetRange(0, 2), Is.EqualTo(new[] { "a", "b" }));
        }
    }
}
