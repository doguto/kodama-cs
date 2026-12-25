using System.Collections.Generic;
using System.Linq;
using Kodama.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Kodama.Tests
{
    public class TreeLayoutTests
    {
        static TreeLayoutNode Node(float width, float height, params TreeLayoutNode[] children)
        {
            var node = new TreeLayoutNode(new Vector2(width, height));
            node.Children.AddRange(children);
            return node;
        }

        static TreeLayoutNode Leaf(float width = 100) => Node(width, 40);

        static float CenterOf(TreeLayoutNode node) => node.Position.x + node.Size.x / 2;

        static IEnumerable<TreeLayoutNode> All(TreeLayoutNode node) => node.Children.SelectMany(All).Prepend(node);

        [Test]
        public void PutsTheParentAtTheCenterOfItsChildren()
        {
            var root = Node(60, 40, Leaf(), Leaf(200), Leaf());
            TreeLayout.Arrange(new[] { root });

            Assert.That(CenterOf(root), Is.EqualTo((CenterOf(root.Children[0]) + CenterOf(root.Children[2])) / 2).Within(0.01f));
        }

        [Test]
        public void AlignsNodesOfTheSameDepth()
        {
            var tall = Node(100, 200, Leaf());
            var small = Node(100, 40, Leaf());
            TreeLayout.Arrange(new[] { Node(100, 40, tall, small) });

            Assert.That(small.Position.y, Is.EqualTo(tall.Position.y));
            Assert.That(small.Children[0].Position.y, Is.EqualTo(tall.Children[0].Position.y));
            Assert.That(small.Children[0].Position.y, Is.GreaterThan(tall.Position.y + 200));
        }

        // 下の広い部分木の上に空きがあれば、隣の葉をそこへ寄せる
        [Test]
        public void PutsALeafAboveAWideSubtree()
        {
            var wide = Node(100, 40, Leaf(), Leaf(), Leaf());
            var leaf = Leaf();
            TreeLayout.Arrange(new[] { Node(100, 40, wide, leaf) });

            Assert.That(leaf.Position.x, Is.LessThan(wide.Children[2].Position.x + 100));
        }

        [Test]
        public void KeepsTheOrderAndNeverOverlaps()
        {
            var random = new System.Random(1);
            TreeLayoutNode Create(int depth)
                => Node(random.Next(20, 240), random.Next(20, 120), Enumerable.Range(0, depth == 0 ? 0 : random.Next(0, 4)).Select(_ => Create(depth - 1)).ToArray());

            for (var i = 0; i < 100; i++)
            {
                var roots = new[] { Create(5), Create(5) };
                TreeLayout.Arrange(roots);

                foreach (var level in roots.SelectMany(All).GroupBy(node => node.Position.y))
                {
                    // All は前順なので、同じ深さの中では左から右の順になる
                    level.Aggregate((left, right) =>
                    {
                        Assert.That(right.Position.x, Is.GreaterThan(left.Position.x + left.Size.x));
                        return right;
                    });
                }
            }
        }
    }
}
