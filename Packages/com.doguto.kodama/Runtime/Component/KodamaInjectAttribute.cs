using System;

namespace Kodama
{
    // Instantiate のとき、InjectTable からフィールドの型で引いて入れる
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class KodamaInjectAttribute : Attribute
    {
    }
}
