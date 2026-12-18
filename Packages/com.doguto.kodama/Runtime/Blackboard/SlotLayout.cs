using System;
using System.Collections.Generic;

namespace Kodama
{
    internal readonly struct BlackboardKey
    {
        public readonly string Name;
        public readonly SlotType Type;

        public BlackboardKey(string name, SlotType type)
        {
            Name = name;
            Type = type;
        }
    }

    // ツリーが使うキーの並び. 番号は個体ごとの Slot[] の添字. Template ごとに 1 つで、全個体で共有する
    internal sealed class SlotLayout
    {
        public readonly BlackboardKey[] Keys;
        readonly Dictionary<string, int> indices = new Dictionary<string, int>();

        public SlotLayout(BlackboardKey[] keys)
        {
            Keys = keys;
            for (var i = 0; i < keys.Length; i++)
            {
                if (!indices.TryAdd(keys[i].Name, i)) throw new ArgumentException($"duplicate key: {keys[i].Name}");
            }
        }

        // 無ければ -1
        public int GetIndex(string name) => indices.TryGetValue(name, out var index) ? index : -1;
    }
}
