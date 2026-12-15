using System;

namespace Kodama
{
    // 構築（定義ファイルの検査・Template の構築・Instantiate）の誤り. tick 中には投げない
    public sealed class KodamaBuildException : Exception
    {
        public readonly Location? Location;

        public KodamaBuildException(string message)
            : base(message)
        {
        }

        // メッセージは "file:line:column: message"
        public KodamaBuildException(Location location, string message)
            : base(location + ": " + message)
        {
            Location = location;
        }
    }
}
