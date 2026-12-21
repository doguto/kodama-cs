using System;
using UnityEngine;

namespace Kodama
{
    public sealed class Context
    {
        static readonly Func<double> UnityTime = () => Time.timeAsDouble;

        // テストが差し替える
        internal Func<double> Clock = UnityTime;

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
                    now = Clock();
                    hasNow = true;
                }

                return now;
            }
        }

        internal void ResetTick() => hasNow = false;
    }
}
