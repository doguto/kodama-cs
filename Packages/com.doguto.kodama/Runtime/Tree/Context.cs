using UnityEngine;

namespace Kodama
{
    public sealed class Context
    {
        double now;
        bool hasNow;

        internal Context()
        {
        }

        // 秒. 時計は tick ごとに、読まれたときだけ1回読む
        public double Now
        {
            get
            {
                if (!hasNow)
                {
                    now = Time.timeAsDouble;
                    hasNow = true;
                }

                return now;
            }
        }

        internal void ResetTick() => hasNow = false;
    }
}
