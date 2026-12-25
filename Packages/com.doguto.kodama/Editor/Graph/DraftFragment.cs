using System;
using UnityEngine;

namespace Kodama.Editor
{
    // どこにもつながっていない部分木. XML には書けないので、下書きの中だけにある
    [Serializable]
    internal sealed class DraftFragment
    {
        public string TreeId;
        public string Text;

        // 根のノードの、上辺の中央
        public Vector2 Position;
    }
}
