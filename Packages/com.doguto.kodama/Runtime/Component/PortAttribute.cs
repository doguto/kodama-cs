using System;

namespace Kodama
{
    // In<T> / Out<T> のフィールドに付ける. 既定値はフィールド初期化子に書く
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PortAttribute : Attribute
    {
        // 省略したときはフィールド名
        public string Name { get; }

        public PortAttribute()
        {
        }

        public PortAttribute(string name)
        {
            Name = name;
        }
    }
}
