namespace Bench
{
    // 配達ロボットの電池と荷物. 電池は 10 tick に 1 減り（充電中は 3 増え）、荷物は 120 tick に 1 個届いて、つかむと消える
    public struct DeliverySensors
    {
        public const int Period = 10;
        const int ItemPeriod = 12;

        int battery;
        int previousHolding;
        bool isItemVisible;

        public static DeliverySensors Create() => new DeliverySensors { battery = 100 };

        // Period tick ごとに、change を 0 から 1 ずつ増やして tick の前に呼ぶ
        public void Update(DeliveryTree tree, int change)
        {
            battery += tree.Charging != 0 ? 3 : -1;
            if (battery < 0) battery = 0;
            if (battery > 100) battery = 100;

            var holding = tree.Holding;
            if (holding != 0 && previousHolding == 0) isItemVisible = false;
            previousHolding = holding;
            if (change % ItemPeriod == 0) isItemVisible = true;

            tree.SetSensors(battery, isItemVisible ? 1 : 0);
        }
    }
}
