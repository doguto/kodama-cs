using System;

namespace Kodama
{
    // KodamaTreeAsset を使わずに渡す定義ファイル
    public sealed class KodamaSource
    {
        // エラーの位置に出す名前. パスや URL など、どのファイルか分かるもの
        public readonly string Name;

        // XML のテキスト
        public readonly string Text;

        public KodamaSource(string name, string text)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }
    }
}
