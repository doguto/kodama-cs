using System;

namespace Kodama
{
    // In<T> / Out<T> のフィールドに付ける
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PortAttribute : Attribute
    {
        // 省略したときはフィールド名
        public string Name { get; }

        // 省略されたときの値. In のみ. 属性に書けない型は文字列で書く（"1,2,3" など）
        public object Default { get; set; }

        public PortAttribute()
        {
        }

        public PortAttribute(string name)
        {
            Name = name;
        }
    }
}
