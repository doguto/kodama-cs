using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kodama.Editor
{
    // ツリーを上から下へ並べる. 親は子の中央に置き、同じ深さのノードは上端をそろえる.
    // 部分木どうしは、深さごとの端が重ならないところまで寄せる
    internal static class TreeLayout
    {
        const float HorizontalGap = 24;
        const float VerticalGap = 28;

        public static void Arrange(IReadOnlyList<TreeLayoutNode> roots)
        {
            var heights = new List<float>();
            foreach (var root in roots)
            {
                MeasureHeights(root, 0, heights);
            }

            var centers = new Dictionary<TreeLayoutNode, float>();
            PlaceSiblings(roots, centers);
            foreach (var root in roots)
            {
                SetPositions(root, 0, 0, 0, centers, heights);
            }
        }

        // moved をまとめて右へずらし、fixedNodes に重ならないようにする
        public static void AvoidOverlap(IReadOnlyList<TreeLayoutNode> moved, IReadOnlyList<TreeLayoutNode> fixedNodes)
        {
            for (var isMoved = true; isMoved;)
            {
                isMoved = false;
                foreach (var node in moved)
                {
                    foreach (var other in fixedNodes)
                    {
                        if (!new Rect(node.Position, node.Size).Overlaps(new Rect(other.Position, other.Size))) continue;
                        var offset = other.Position.x + other.Size.x + HorizontalGap - node.Position.x;
                        foreach (var item in moved)
                        {
                            item.Position += new Vector2(offset, 0);
                        }
                        isMoved = true;
                    }
                }
            }
        }

        static void MeasureHeights(TreeLayoutNode node, int depth, List<float> heights)
        {
            if (depth == heights.Count) heights.Add(0);
            heights[depth] = Math.Max(heights[depth], node.Size.y);
            foreach (var child in node.Children)
            {
                MeasureHeights(child, depth + 1, heights);
            }
        }

        // siblings の中心を、両端の兄弟の中央を 0 として centers に入れる. 戻り値は、深さごとの左右の端
        static List<(float Left, float Right)> PlaceSiblings(IReadOnlyList<TreeLayoutNode> siblings, Dictionary<TreeLayoutNode, float> centers)
        {
            var merged = new List<(float Left, float Right)>();
            foreach (var sibling in siblings)
            {
                var edges = PlaceSiblings(sibling.Children, centers);
                edges.Insert(0, (-sibling.Size.x / 2, sibling.Size.x / 2));

                var center = merged.Count == 0 ? 0 : float.MinValue;
                for (var depth = 0; depth < Math.Min(merged.Count, edges.Count); depth++)
                {
                    center = Math.Max(center, merged[depth].Right + HorizontalGap - edges[depth].Left);
                }
                centers[sibling] = center;

                for (var depth = 0; depth < edges.Count; depth++)
                {
                    var right = edges[depth].Right + center;
                    if (depth < merged.Count) merged[depth] = (merged[depth].Left, right);
                    else merged.Add((edges[depth].Left + center, right));
                }
            }
            if (siblings.Count == 0) return merged;

            var middle = (centers[siblings[0]] + centers[siblings[siblings.Count - 1]]) / 2;
            foreach (var sibling in siblings)
            {
                centers[sibling] -= middle;
            }
            return merged.ConvertAll(edge => (edge.Left - middle, edge.Right - middle));
        }

        static void SetPositions(TreeLayoutNode node, int depth, float parentCenter, float top, Dictionary<TreeLayoutNode, float> centers, List<float> heights)
        {
            var center = parentCenter + centers[node];
            node.Position = new Vector2(center - node.Size.x / 2, top);
            foreach (var child in node.Children)
            {
                SetPositions(child, depth + 1, center, top + heights[depth] + VerticalGap, centers, heights);
            }
        }
    }
}
