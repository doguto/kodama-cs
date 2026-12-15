using System;

namespace Kodama
{
    // 定義ファイルの誤りと、構築時の誤り. tick 中には投げない
    public sealed class KodamaException : Exception
    {
        public readonly Location? Location;

        public KodamaException(string message)
            : base(message)
        {
        }

        // メッセージは "file:line:column: message"
        public KodamaException(Location location, string message)
            : base(location + ": " + message)
        {
            Location = location;
        }
    }
}
