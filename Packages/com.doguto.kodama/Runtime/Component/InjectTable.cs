using System;
using System.Collections.Generic;

namespace Kodama
{
    // [KodamaInject] に渡すものの表. 個体ごとに作り、Instantiate に渡す
    public sealed class InjectTable
    {
        readonly Dictionary<Type, object> values = new Dictionary<Type, object>();

        // T の型で登録する. 基底クラスやインターフェースで引かせたいときは Add<IFoo>(foo) のように型を書く
        public InjectTable Add<T>(T value) where T : class
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (!values.TryAdd(typeof(T), value)) throw new ArgumentException($"{typeof(T)} is already added");
            return this;
        }

        // 生成された Bind が Instantiate のときに呼ぶ. 型が完全に一致するものだけを引く
        public T Require<T>(string node, string field) where T : class
        {
            if (values.TryGetValue(typeof(T), out var value)) return (T)value;
            throw new KodamaBuildException($"{node}.{field}: {typeof(T)} is not in the InjectTable");
        }
    }
}
