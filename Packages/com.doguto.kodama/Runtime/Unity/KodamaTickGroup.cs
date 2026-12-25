using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace Kodama
{
    // 多数のツリーを 1 つの Update でまとめて tick する. 個体ごとに Update を呼ばせるより速い
    public sealed class KodamaTickGroup : MonoBehaviour
    {
        // 足した順. 外したところは null にし、次の Update で詰める
        readonly List<Tree> trees = new List<Tree>();

        // tick 中に足したものは、次のフレームから tick する
        public void Add(Tree tree)
        {
            if (tree == null) throw new ArgumentNullException(nameof(tree));
            Assert.IsFalse(trees.Contains(tree), "the tree is already in the group");
            trees.Add(tree);
        }

        // 実行中のノードは止めない. 止めるなら Tree.Halt() も呼ぶ. 入っていなければ何もしない
        public void Remove(Tree tree)
        {
            var index = trees.IndexOf(tree);
            if (index >= 0) trees[index] = null;
        }

        // 実行中のツリーの表示が読む. null を含む
        internal IReadOnlyList<Tree> Trees => trees;

        void Update()
        {
            var count = trees.Count;
            var kept = 0;
            for (var i = 0; i < count; i++)
            {
                var tree = trees[i];
                if (tree == null) continue;

                // tick 中の Remove が正しい位置を見つけられるよう、tick の前に詰める
                if (kept != i)
                {
                    trees[kept] = tree;
                    trees[i] = null;
                }
                kept++;

                // 1 つの例外で残りのツリーが止まらないようにする. 個体ごとに Update を持つときと同じ
                try
                {
                    tree.Tick();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
            trees.RemoveRange(kept, count - kept);
        }
    }
}
