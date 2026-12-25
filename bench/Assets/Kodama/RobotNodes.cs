using Bench;

namespace Kodama.Bench
{
    // ロボコンのシナリオの葉. Grasp と Charge は配達ロボットにあるので、CloseGripper と ChargeBattery にする
    [KodamaNode("NavigateTo")]
    public sealed partial class NavigateTo : ActionNode
    {
        [Port] In<string> goal;
        [KodamaInject] RobotSimulator robot;
        int handle;

        protected override void OnStart() => handle = robot.Navigate(goal.Value);
        protected override Status OnTick() => RobotStatus.Convert(robot.GetNavigation(handle));
        protected override void OnHalt() => robot.CancelNavigation(handle);
    }

    [KodamaNode("LineTrace")]
    public sealed partial class LineTrace : ActionNode
    {
        [Port] In<string> goal;
        [KodamaInject] RobotSimulator robot;
        int handle;

        protected override void OnStart() => handle = robot.Navigate(goal.Value);
        protected override Status OnTick() => RobotStatus.Convert(robot.GetNavigation(handle));
        protected override void OnHalt() => robot.CancelNavigation(handle);
    }

    [KodamaNode("MoveArm")]
    public sealed partial class MoveArm : ActionNode
    {
        [Port] In<string> pose;
        [KodamaInject] RobotSimulator robot;
        int handle;

        protected override void OnStart() => handle = robot.MoveArm(pose.Value);
        protected override Status OnTick() => RobotStatus.Convert(robot.GetArm(handle));
        protected override void OnHalt() => robot.CancelArm(handle);
    }

    [KodamaNode("Aim")]
    public sealed partial class Aim : ActionNode
    {
        [Port] In<int> target;
        [KodamaInject] RobotSimulator robot;
        int handle;

        protected override void OnStart() => handle = robot.Aim(target.Value);
        protected override Status OnTick() => RobotStatus.Convert(robot.GetArm(handle));
        protected override void OnHalt() => robot.CancelArm(handle);
    }

    [KodamaNode("WaitFor")]
    public sealed partial class WaitFor : ActionNode
    {
        [Port] In<bool> signal;
        [Port] In<bool> value = true;

        protected override Status OnTick() => signal.Value == value.Value ? Status.Success : Status.Running;
    }

    [KodamaNode("ChargeBattery")]
    public sealed partial class ChargeBattery : ActionNode
    {
        [Port] In<int> battery;
        [Port] In<int> target;
        [KodamaInject] RobotSimulator robot;

        protected override void OnStart() => robot.SetCharging(true);

        protected override Status OnTick()
        {
            if (battery.Value < target.Value) return Status.Running;
            robot.SetCharging(false);
            return Status.Success;
        }

        protected override void OnHalt() => robot.SetCharging(false);
    }

    [KodamaNode("CloseGripper")]
    public sealed partial class CloseGripper : SyncActionNode
    {
        [KodamaInject] RobotSimulator robot;

        public override NodeResult Tick() => Done(robot.Grasp() ? Status.Success : Status.Failure);
    }

    [KodamaNode("Release")]
    public sealed partial class Release : SyncActionNode
    {
        [KodamaInject] RobotSimulator robot;

        public override NodeResult Tick()
        {
            robot.Release();
            return Done(Status.Success);
        }
    }

    [KodamaNode("Shoot")]
    public sealed partial class Shoot : SyncActionNode
    {
        [KodamaInject] RobotSimulator robot;

        public override NodeResult Tick()
        {
            robot.Shoot();
            return Done(Status.Success);
        }
    }

    [KodamaNode("DetectTarget")]
    public sealed partial class DetectTarget : SyncActionNode
    {
        [Port] Out<int> target;
        [KodamaInject] RobotSimulator robot;

        public override NodeResult Tick()
        {
            target.Set(robot.LitTarget);
            return Done(Status.Success);
        }
    }

    [KodamaNode("DetectColor")]
    public sealed partial class DetectColor : SyncActionNode
    {
        [Port] Out<string> color;
        [KodamaInject] RobotSimulator robot;

        public override NodeResult Tick()
        {
            color.Set(robot.DetectColor());
            return Done(Status.Success);
        }
    }

    static class RobotStatus
    {
        public static Status Convert(GoalStatus status)
        {
            switch (status)
            {
                case GoalStatus.Running: return Status.Running;
                case GoalStatus.Succeeded: return Status.Success;
                default: return Status.Failure;
            }
        }
    }
}
