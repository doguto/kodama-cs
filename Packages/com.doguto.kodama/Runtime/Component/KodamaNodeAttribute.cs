using System;

namespace Kodama
{
    // 定義ファイルに書く名前で ComponentRegistry に登録する
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class KodamaNodeAttribute : Attribute
    {
        public string Name { get; }

        public KodamaNodeAttribute(string name)
        {
            Name = name;
        }
    }
}
