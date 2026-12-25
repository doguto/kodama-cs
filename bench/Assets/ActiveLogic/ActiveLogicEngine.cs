using Active.Core;
using Active.Core.Details;
using UnityEngine;
using static Active.Status;

namespace Bench.ActiveLogic
{
    // ツリーを C# の式で書くライブラリで、ノードのオブジェクトがない. 個数や深さを変えるケースはループと再帰で書く
    sealed class ActiveLogicEngine : Engine
    {
        public override string Name => "active_logic";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            // 既定では Release でも Timeout がログの文字列を毎 tick 作る
            status.log = false;
            All.Add(new ActiveLogicEngine());
        }

        public override BenchTree Create(Case benchCase, int size) => benchCase == Case.SubTree ? null : new ActiveLogicTree(benchCase, size);

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot) => new ActiveLogicScenarioTree(new RobotWorld(robot), rule);

        public override DeliveryTree CreateDelivery()
        {
            var world = new World();
            return new ActiveLogicDeliveryTree(new Robot(world), world);
        }
    }

    sealed class ActiveLogicTree : BenchTree
    {
        readonly World world = new World();
        readonly Case benchCase;
        readonly int size;

        public ActiveLogicTree(Case benchCase, int size)
        {
            this.benchCase = benchCase;
            this.size = size;
        }

        public override void Tick() => Step();

        status Step()
        {
            switch (benchCase)
            {
                case Case.Leaf: return Noop();
                case Case.Wide:
                {
                    var result = Noop();
                    for (var i = 1; i < size; i++) result = result && Noop();
                    return result;
                }
                case Case.Script:
                {
                    var result = Increment();
                    for (var i = 1; i < size; i++) result = result && Increment();
                    return result;
                }
                case Case.Depth: return Sequence(size);
                default: return Check(size);
            }
        }

        status Noop()
        {
            world.Sink++;
            return done();
        }

        status Increment()
        {
            world.X++;
            return done();
        }

        status Sequence(int depth) => depth == 0 ? cont() : Sequence(depth - 1) && done();

        status Check(int depth) => depth == 0 ? cont() : world.X > 0 ? Check(depth - 1) : fail();
    }

    sealed class ActiveLogicDeliveryTree : WorldTree
    {
        readonly Robot robot;
        int frame;

        public ActiveLogicDeliveryTree(Robot robot, World world) : base(world) => this.robot = robot;

        // 状態を持つノードを使うときは、1 tick を Enter と Exit で囲む
        public override void Tick()
        {
            RoR.Enter(robot, frame, 1);
            robot.Step();
            RoR.Exit(robot, ref frame);
        }
    }

    // 状態を持つノードは、ドキュメントで速いとされるフィールドに置く書き方にする
    sealed class Robot : Active.Core.Task
    {
        readonly World world;
        readonly Sel root = new Sel();
        readonly Seq deliver = new Seq();
        readonly Seq pickUp = new Seq();
        readonly Seq recharge = new Seq();
        readonly Timeout waitTimeout = new Timeout(3);
        string target;
        int elapsed;

        public Robot(World world) => this.world = world;

        public override status Step() => root.Repeat()
            - root.@do?[DeliverWhileBatteryIsEnough()]
            - root.@do?[Recharge()];

        status DeliverWhileBatteryIsEnough()
        {
            if (world.Battery >= 30) return Deliver();
            deliver.Reset();
            pickUp.Reset();
            waitTimeout.Reset();
            elapsed = 0;
            return fail();
        }

        status Deliver() => deliver.Repeat()
            + deliver.@do?[world.Holding != 0 ? done() : PickUp()]
            + deliver.@do?[MoveTo("shelf", 40)]
            + deliver.@do?[FinishDelivery()];

        status PickUp() => pickUp.Repeat()
            + pickUp.@do?[MoveTo("conveyor", 40)]
            + pickUp.@do?[WaitForItem()]
            + pickUp.@do?[Grasp(3)];

        status Recharge() => recharge.Repeat()
            + recharge.@do?[MoveTo("dock", 30)]
            + recharge.@do?[world.TryFinishCharging(90) ? done() : cont()];

        status MoveTo(string goal, int ticks)
        {
            if (elapsed == 0) target = goal;
            if (++elapsed < ticks) return cont();
            elapsed = 0;
            return done();
        }

        status WaitForItem() => waitTimeout.pass?[world.ItemVisible > 0 ? done() : cont()];

        status Grasp(int limit)
        {
            for (var i = 0; i < limit; i++)
            {
                if (world.TryGrasp()) return done();
            }
            return fail();
        }

        status FinishDelivery()
        {
            world.Deliver();
            return done();
        }
    }
}
