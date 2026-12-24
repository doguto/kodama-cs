using System;

namespace Kodama.Bench
{
    // 配達ロボットのまわり. 電池は 10 tick に 1 減り（充電中は 3 増え）、荷物は 120 tick に 1 個届いて、つかむと消える
    sealed class Delivery
    {
        readonly Blackboard blackboard;
        long battery = 100;
        long previousHolding;
        bool itemPresent;

        public Delivery(Blackboard blackboard)
        {
            this.blackboard = blackboard;
        }

        // 10 tick に 1 回呼ぶ. count は呼んだ回数
        public void Update(int count)
        {
            battery = Math.Clamp(battery + (blackboard.Get<long>("charging") != 0 ? 3 : -1), 0, 100);

            var holding = blackboard.Get<long>("holding");
            if (holding != 0 && previousHolding == 0) itemPresent = false;
            previousHolding = holding;
            if (count % 12 == 0) itemPresent = true;

            blackboard.Set("battery", battery);
            blackboard.Set("item_visible", itemPresent ? 1L : 0L);
        }
    }
}
