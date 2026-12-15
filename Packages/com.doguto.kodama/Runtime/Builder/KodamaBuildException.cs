using System;

namespace Kodama
{
    public sealed class KodamaBuildException : Exception
    {
        public readonly Location? Location;

        public KodamaBuildException(string message)
            : base(message)
        {
        }

        // "file:line:column: message"
        public KodamaBuildException(Location location, string message)
            : base(location + ": " + message)
        {
            Location = location;
        }
    }
}
