using System;
using System.Linq;

namespace Bench
{
    // ノードを組み立てるライブラリで共通の、シナリオのツリー. C++ 版の BrainTree の scenarios.cpp と同じ形.
    // ライブラリごとに、ノードの作り方だけを書く
    public abstract class ScenarioBuilder<TNode>
    {
        protected readonly RobotWorld world;
        readonly RobotSimulator robot;

        protected ScenarioBuilder(RobotWorld world)
        {
            this.world = world;
            robot = world.Robot;
        }

        protected abstract TNode Sequence(params TNode[] children);
        protected abstract TNode Selector(params TNode[] children);

        // 全部が Success なら Success
        protected abstract TNode Parallel(params TNode[] children);

        // 子が動いている間も条件を確かめ、false になったら子を止めて Failure
        protected abstract TNode Guard(Func<bool> condition, TNode child);

        // 子が Failure なら、同じ tick のうちに attempts 回まで試す
        protected abstract TNode Retry(int attempts, TNode child);

        protected abstract TNode Action(RobotAction action);

        // すぐ終わる葉
        protected abstract TNode Check(Func<bool> condition);

        TNode Do(System.Action action) => Check(() =>
        {
            action();
            return true;
        });

        TNode NavigateTo(string goal) => Action(new NavigateTo(robot, goal));
        TNode MoveArm(string pose) => Action(new MoveArm(robot, pose));
        TNode WaitFor(Func<bool> condition) => Action(new WaitFor(condition));
        TNode Aim() => Action(new Aim(world));
        TNode Grasp() => Retry(3, Check(robot.Grasp));
        TNode Release() => Do(robot.Release);
        TNode Shoot() => Do(robot.Shoot);
        TNode DetectTarget() => Do(() => world.Target = robot.LitTarget);
        TNode DetectColor() => Do(() => world.Color = robot.DetectColor());
        TNode MoveBoth(string goal, string pose) => Parallel(NavigateTo(goal), MoveArm(pose));

        public TNode Build(Rule rule)
        {
            switch (rule)
            {
                case Rule.Shooter: return CreateShooter();
                case Rule.Relay: return CreateRelay();
                case Rule.Collector: return CreateCollector();
                case Rule.Sorter: return CreateSorter();
                default: return CreateMatch();
            }
        }

        TNode CreateShooter() => Guard(() => !world.Emergency, Sequence(WaitFor(() => world.Loaded), DetectTarget(), Aim(), Shoot()));

        TNode CreateRelay() => Guard(() => !world.TimeUp, Sequence(
            NavigateTo("start"),
            WaitFor(() => world.Baton),
            Grasp(),
            Leg("checkpoint1"),
            Leg("checkpoint2"),
            Leg("checkpoint3"),
            NavigateTo("goal"),
            Release()));

        TNode Leg(string checkpoint) => Sequence(NavigateTo(checkpoint), WaitFor(() => world.Green));

        TNode CreateCollector() => Selector(
            Guard(() => world.Battery >= 30, Sequence(Collect("zone_a", 0), Collect("zone_b", 1), Collect("zone_c", 2), Collect("zone_d", 3))),
            Recharge());

        TNode Collect(string zone, int ball) => Sequence(
            NavigateTo(zone),
            Selector(
                Check(() => !world.Ball[ball]),
                Sequence(Grasp(), Do(() => world.Ball[ball] = false), NavigateTo("goal"), Release())));

        TNode Recharge() => Sequence(NavigateTo("dock"), Action(new ChargeBattery(world, 90)));

        TNode CreateSorter() => Guard(() => !world.Emergency, Selector(
            Sequence(Check(() => world.Timeout), MoveBoth("start", "stow"), WaitFor(() => !world.Timeout)),
            Sequence(Check(() => world.Battery < 30), UnloadAndRecharge()),
            Guard(() => !world.Timeout && world.Battery >= 30, Sort())));

        TNode Sort() => Sequence(
            // 詰まっていないフィーダーにブロックがあればそこへ（A が先）. なければ A で待つ
            Selector(
                Sequence(Check(() => world.Block[0] && !world.Jam[0]), Pick("feeder_a", "feeder_a_button", 0)),
                Sequence(Check(() => world.Block[1] && !world.Jam[1]), Pick("feeder_b", "feeder_b_button", 1)),
                Pick("feeder_a", "feeder_a_button", 0)),
            Identify(),
            Selector(
                Check(() => world.Bonus == world.LastBonus),
                Do(() =>
                {
                    world.LastBonus = world.Bonus;
                    world.Count[4] = 0;
                })),
            Selector(
                Sequence(Check(() => world.Color == world.Bonus && world.Count[4] < 4), Place("bonus_bin", 4, 4)),
                Sequence(Check(() => world.Color == "red"), Place("red_bin", 0, 8)),
                Sequence(Check(() => world.Color == "green"), Place("green_bin", 1, 8)),
                Sequence(Check(() => world.Color == "blue"), Place("blue_bin", 2, 8)),
                Sequence(Check(() => world.Color == "yellow"), Place("yellow_bin", 3, 8)),
                Sequence(Check(() => world.Color == "black"), Reject()),
                Reject()));

        TNode Pick(string feeder, string button, int index) => Sequence(
            MoveBoth(feeder, "pick"),
            Selector(
                Check(() => !world.Jam[index]),
                Sequence(NavigateTo(button), MoveArm("press"), WaitFor(() => !world.Jam[index]), MoveBoth(feeder, "pick"))),
            Guard(() => !world.Jam[index], WaitFor(() => world.Block[index])),
            Grasp(),
            WaitFor(() => world.Holding));

        TNode Identify() => Sequence(
            DetectColor(),
            Selector(
                Check(() => world.Color != "unknown"),
                Sequence(
                    MoveArm("rotate"),
                    DetectColor(),
                    Selector(Check(() => world.Color != "unknown"), Sequence(MoveArm("rotate"), DetectColor())))));

        TNode Place(string bin, int index, int capacity) => Sequence(
            Guard(() => world.Holding, Sequence(
                MoveBoth(bin, "place"),
                Selector(Check(() => world.Count[index] < capacity), SwapBin(bin, index)))),
            Release(),
            Do(() => world.Count[index]++),
            WaitFor(() => !world.Holding));

        TNode SwapBin(string bin, int index) => Sequence(
            MoveArm("take_bin"),
            NavigateTo("bin_storage"),
            MoveArm("put_bin"),
            WaitFor(() => world.Spare),
            MoveArm("take_bin"),
            NavigateTo(bin),
            MoveArm("put_bin"),
            MoveArm("place"),
            Do(() => world.Count[index] = 0));

        TNode Reject() => Sequence(
            Guard(() => world.Holding, MoveBoth("reject_bin", "place")),
            Release(),
            WaitFor(() => !world.Holding));

        TNode UnloadAndRecharge() => Sequence(
            Selector(Check(() => !world.Holding), Sequence(NavigateTo("reject_bin"), Release())),
            MoveBoth("dock", "stow"),
            Action(new ChargeBattery(world, 90)));

        TNode CreateMatch() => Guard(() => !world.Emergency, Selector(
            Sequence(
                Check(() => world.Phase == "setup"),
                Do(() =>
                {
                    world.AutoDone = false;
                    world.Parked = false;
                })),
            Sequence(Check(() => world.Phase == "auto"), Selector(Check(() => world.AutoDone), Autonomous())),
            Sequence(
                Check(() => world.Phase == "endgame"),
                Selector(Check(() => world.Parked), Sequence(NavigateTo("park"), Do(() => world.Parked = true)))),
            Guard(() => world.Phase == "teleop", Selector(
                Guard(() => world.Battery >= 30, Selector(
                    Sequence(Selector(Enumerable.Range(0, 6).Select(PickUp).ToArray()), Score()),
                    NavigateTo("center"))),
                Recharge()))));

        TNode Autonomous() => Sequence(
            NavigateTo("auto_spot_1"),
            DetectTarget(),
            Aim(),
            Shoot(),
            NavigateTo("auto_ball"),
            Grasp(),
            NavigateTo("auto_spot_2"),
            DetectTarget(),
            Aim(),
            Shoot(),
            Do(() => world.AutoDone = true));

        TNode PickUp(int zone) => Sequence(
            Check(() => world.Ball[zone]),
            Sequence(NavigateTo("zone_" + (zone + 1)), Grasp(), Do(() => world.Ball[zone] = false)));

        TNode Score() => Sequence(NavigateTo("shooting_spot"), DetectTarget(), Aim(), Shoot());
    }
}
