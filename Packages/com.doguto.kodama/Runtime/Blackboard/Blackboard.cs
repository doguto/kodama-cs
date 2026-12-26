using System;
using System.Collections.Generic;

namespace Kodama
{
    // 名前での読み書きは tick の外（初期値・セーブ／ロード・デバッグ）で使う. ツリーはスロットを直接読み書きする
    // ツリーと同じくメインスレッドから使う. ロックはしない
    public sealed class Blackboard
    {
        // While の条件が読むスロットの値が変わるたびに進む.
        // 前に条件を確かめたときと同じなら、条件の結果も同じ
        internal uint WatchedVersion;

        readonly Dictionary<string, Slot> slots = new Dictionary<string, Slot>();

        // 無いキーは T の型で作る
        public void Set<T>(string key, T value)
        {
            if (!slots.TryGetValue(key, out var slot))
            {
                slot = new Slot<T>();
                slots.Add(key, slot);
            }
            var typed = slot as Slot<T>;
            if (typed == null) ThrowTypeMismatchException<T>(key, slot);
            typed.Write(value);
        }

        public T Get<T>(string key)
        {
            if (!slots.TryGetValue(key, out var slot)) throw new KeyNotFoundException($"blackboard has no key '{key}'");
            var typed = slot as Slot<T>;
            if (typed == null) ThrowTypeMismatchException<T>(key, slot);
            return typed.Value;
        }

        // ツリーが使うキーのスロットを並べて返す. 無いキーは作り、あるキーは型を確かめる
        internal Slot[] Allocate(SlotLayout layout)
        {
            var result = new Slot[layout.Keys.Length];
            for (var i = 0; i < result.Length; i++)
            {
                var key = layout.Keys[i];
                if (slots.TryGetValue(key.Name, out var slot))
                {
                    if (slot.Type != key.Type)
                    {
                        throw new KodamaBuildException(
                            $"blackboard key '{key.Name}' is {slot.Type.ValueType} but the tree uses it as {key.Type.ValueType}");
                    }
                }
                else
                {
                    slot = key.Type.Create();
                    slots.Add(key.Name, slot);
                }
                result[i] = slot;
            }
            return result;
        }

        static void ThrowTypeMismatchException<T>(string key, Slot slot) =>
            throw new ArgumentException($"blackboard key '{key}' is {slot.Type.ValueType}, not {typeof(T)}");
    }
}
