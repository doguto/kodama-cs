using System;

namespace Bench
{
    public enum ActionResult
    {
        Running,
        Success,
        Failure,
    }

    // 何 tick かかかる葉の中身. 終わる前に中断されたときだけ Halt を呼ぶ
    public abstract class RobotAction
    {
        public virtual void Start()
        {
        }

        public abstract ActionResult Tick();

        public virtual void Halt()
        {
        }

        protected static ActionResult ToResult(GoalStatus status)
        {
            switch (status)
            {
                case GoalStatus.Running: return ActionResult.Running;
                case GoalStatus.Succeeded: return ActionResult.Success;
                default: return ActionResult.Failure;
            }
        }
    }

    public sealed class NavigateTo : RobotAction
    {
        readonly RobotSimulator robot;
        readonly string goal;
        int handle;

        public NavigateTo(RobotSimulator robot, string goal)
        {
            this.robot = robot;
            this.goal = goal;
        }

        public override void Start() => handle = robot.Navigate(goal);
        public override ActionResult Tick() => ToResult(robot.GetNavigation(handle));
        public override void Halt() => robot.CancelNavigation(handle);
    }

    public sealed class MoveArm : RobotAction
    {
        readonly RobotSimulator robot;
        readonly string pose;
        int handle;

        public MoveArm(RobotSimulator robot, string pose)
        {
            this.robot = robot;
            this.pose = pose;
        }

        public override void Start() => handle = robot.MoveArm(pose);
        public override ActionResult Tick() => ToResult(robot.GetArm(handle));
        public override void Halt() => robot.CancelArm(handle);
    }

    public sealed class Aim : RobotAction
    {
        readonly RobotWorld world;
        int handle;

        public Aim(RobotWorld world) => this.world = world;

        public override void Start() => handle = world.Robot.Aim(world.Target);
        public override ActionResult Tick() => ToResult(world.Robot.GetArm(handle));
        public override void Halt() => world.Robot.CancelArm(handle);
    }

    public sealed class WaitFor : RobotAction
    {
        readonly Func<bool> condition;

        public WaitFor(Func<bool> condition) => this.condition = condition;

        public override ActionResult Tick() => condition() ? ActionResult.Success : ActionResult.Running;
    }

    public sealed class ChargeBattery : RobotAction
    {
        readonly RobotWorld world;
        readonly int target;

        public ChargeBattery(RobotWorld world, int target)
        {
            this.world = world;
            this.target = target;
        }

        public override void Start() => world.Robot.SetCharging(true);

        public override ActionResult Tick()
        {
            if (world.Battery < target) return ActionResult.Running;
            world.Robot.SetCharging(false);
            return ActionResult.Success;
        }

        public override void Halt() => world.Robot.SetCharging(false);
    }
}
