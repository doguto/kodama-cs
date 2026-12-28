using UnityEngine;

namespace Kodama
{
    public sealed class Context
    {
        // 自作のノードから見えると、ポートを通さずに読み書きできてしまう
        internal readonly Blackboard Blackboard;

        // ActionNode が終わったら、同じ tick のうちに次の ActionNode へ進む
        internal readonly bool ChainActions;

        readonly bool ignoreTimeScale;
        double now;
        bool hasNow;

        internal Context(Blackboard blackboard, bool ignoreTimeScale, bool chainActions = false)
        {
            Blackboard = blackboard;
            this.ignoreTimeScale = ignoreTimeScale;
            ChainActions = chainActions;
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
