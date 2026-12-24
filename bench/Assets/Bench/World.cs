namespace Bench
{
    // Kodama 以外のライブラリで、葉と条件が読み書きする値. ライブラリの Blackboard より速い、ただのフィールドにする
    public sealed class World
    {
        public int Sink;
        public int X = 1;
        public int Battery = 100;
        public int ItemVisible;
        public int Holding;
        public int Charging;
        public int Delivered;
        public int GraspAttempts;

        // Retry を通るように、1 回おきに失敗する
        public bool TryGrasp()
        {
            if (++GraspAttempts % 2 == 1) return false;
            Holding = 1;
            return true;
        }

        public bool TryFinishCharging(int target)
        {
            var isDone = Battery >= target;
            Charging = isDone ? 0 : 1;
            return isDone;
        }

        public void Deliver()
        {
            Holding = 0;
            Delivered++;
        }
    }

    // World の値で動くツリー
    public abstract class WorldTree : DeliveryTree
    {
        protected readonly World world;

        protected WorldTree(World world) => this.world = world;

        public override int Holding => world.Holding;
        public override int Charging => world.Charging;
        public override int Delivered => world.Delivered;

        public override void SetSensors(int battery, int itemVisible)
        {
            world.Battery = battery;
            world.ItemVisible = itemVisible;
        }
    }
}
