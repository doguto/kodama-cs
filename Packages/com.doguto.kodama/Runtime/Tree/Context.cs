using UnityEngine;

namespace Kodama
{
    public sealed class Context
    {
        readonly bool ignoreTimeScale;
        double now;
        bool hasNow;

        internal Context(bool ignoreTimeScale)
        {
            this.ignoreTimeScale = ignoreTimeScale;
        }

        // 秒. 時計は tick ごとに、読まれたときだけ1回読む
        public double Now
        {
            get
            {
                if (!hasNow)
                {
                    now = ignoreTimeScale ? Time.unscaledTimeAsDouble : Time.timeAsDouble;
                    hasNow = true;
                }

                return now;
            }
        }

        internal void ResetTick() => hasNow = false;
    }
}
