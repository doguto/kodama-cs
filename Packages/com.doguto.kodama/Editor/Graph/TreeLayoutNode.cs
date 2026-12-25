using System.Collections.Generic;
using UnityEngine;

namespace Kodama.Editor
{
    internal sealed class TreeLayoutNode
    {
        public readonly Vector2 Size;
        public readonly List<TreeLayoutNode> Children = new List<TreeLayoutNode>();

        // 左上. TreeLayout が決める
        public Vector2 Position;

        public TreeLayoutNode(Vector2 size) => Size = size;
    }
}
