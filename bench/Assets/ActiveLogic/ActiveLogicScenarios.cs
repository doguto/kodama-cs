using Active.Core;
using static Active.Status;

namespace Bench.ActiveLogic
{
    sealed class ActiveLogicScenarioTree : RobotWorldTree
    {
        readonly ScenarioRobot robot;
        readonly Rule rule;

        public ActiveLogicScenarioTree(RobotWorld world, Rule rule) : base(world)
        {
            robot = new ScenarioRobot(world);
            this.rule = rule;
        }

        public override void Tick() => robot.Step(rule);
    }

    // 中断を知らせる仕組みがない. 前の tick に続けて呼ばれていなければ、最初からやり直す（C++ 版の BrainTree と同じ扱い）
    sealed class ScenarioRobot
    {
        readonly RobotWorld world;
        readonly RobotSimulator robot;
        int tick = 1;

        readonly Steps main;
        readonly Steps auto;
        readonly Choice choice;
        readonly Choice feederChoice;
        readonly Choice binChoice;
        readonly Choice teleopChoice;
        readonly Choice ballChoice;
        readonly Choice ballOrCenter;
        readonly Steps ballAndScore;
        readonly Steps score;
        readonly Steps timeout;
        readonly Steps recharge;
        readonly Steps identify;
        readonly Steps lookAgain;
        readonly Steps lookTwice;
        readonly Steps park;
        readonly Steps[] parts = new Steps[8];
        readonly Steps[] carries = new Steps[8];
        readonly Pick[] picks = new Pick[3];
        readonly Place[] places = new Place[6];
        Goal goal;
        Goal armGoal;
        Goal chargeGoal;

        public ScenarioRobot(RobotWorld world)
        {
            this.world = world;
            robot = world.Robot;
            main = new Steps(this);
            auto = new Steps(this);
            choice = new Choice(this);
            feederChoice = new Choice(this);
            binChoice = new Choice(this);
            teleopChoice = new Choice(this);
            ballChoice = new Choice(this);
            ballOrCenter = new Choice(this);
            ballAndScore = new Steps(this);
            score = new Steps(this);
            timeout = new Steps(this);
            recharge = new Steps(this);
            identify = new Steps(this);
            lookAgain = new Steps(this);
            lookTwice = new Steps(this);
            park = new Steps(this);
            for (var i = 0; i < 8; i++)
            {
                parts[i] = new Steps(this);
                carries[i] = new Steps(this);
            }
            for (var i = 0; i < picks.Length; i++) picks[i] = new Pick(this);
            for (var i = 0; i < places.Length; i++) places[i] = new Place(this);
        }

        public void Step(Rule rule)
        {
            tick++;
            switch (rule)
            {
                case Rule.Shooter: Shooter(); break;
                case Rule.Relay: Relay(); break;
                case Rule.Collector: Collector(); break;
                case Rule.Sorter: Sorter(); break;
                case Rule.Match: Match(); break;
            }
        }

        status Shooter()
        {
            if (world.Emergency) return fail();
            var s = main.Begin();
            return main.End(s
                + s.@do?[WaitFor(world.Loaded)]
                + s.@do?[DetectTarget()]
                + s.@do?[Aim()]
                + s.@do?[Shoot()]);
        }

        status Relay()
        {
            if (world.TimeUp) return fail();
            var s = main.Begin();
            return main.End(s
                + s.@do?[NavigateTo("start")]
                + s.@do?[WaitFor(world.Baton)]
                + s.@do?[Grasp()]
                + s.@do?[Leg(0, "checkpoint1")]
                + s.@do?[Leg(1, "checkpoint2")]
                + s.@do?[Leg(2, "checkpoint3")]
                + s.@do?[NavigateTo("goal")]
                + s.@do?[Release()]);
        }

        status Leg(int index, string checkpoint)
        {
            var s = parts[index].Begin();
            return parts[index].End(s
                + s.@do?[NavigateTo(checkpoint)]
                + s.@do?[WaitFor(world.Green)]);
        }

        status Collector()
        {
            var s = choice.Begin();
            return choice.End(s
                - s.@do?[world.Battery >= 30 ? CollectAll() : fail()]
                - s.@do?[Recharge()]);
        }

        status CollectAll()
        {
            var s = main.Begin();
            return main.End(s
                + s.@do?[Collect(0, "zone_a")]
                + s.@do?[Collect(1, "zone_b")]
                + s.@do?[Collect(2, "zone_c")]
                + s.@do?[Collect(3, "zone_d")]);
        }

        status Collect(int index, string zone)
        {
            var s = parts[index].Begin();
            return parts[index].End(s
                + s.@do?[NavigateTo(zone)]
                + s.@do?[carries[index].IsRunning || world.Ball[index] ? CarryBall(index) : done()]);
        }

        status CarryBall(int index)
        {
            var s = carries[index].Begin();
            return carries[index].End(s
                + s.@do?[Grasp()]
                + s.@do?[ForgetBall(index)]
                + s.@do?[NavigateTo("goal")]
                + s.@do?[Release()]);
        }

        status ForgetBall(int index)
        {
            world.Ball[index] = false;
            return done();
        }

        status Recharge()
        {
            var s = recharge.Begin();
            return recharge.End(s
                + s.@do?[NavigateTo("dock")]
                + s.@do?[Charge()]);
        }

        status Sorter()
        {
            if (world.Emergency) return fail();
            var s = choice.Begin();
            return choice.End(s
                - s.@do?[timeout.IsRunning || world.Timeout ? WaitForTimeout() : fail()]
                - s.@do?[recharge.IsRunning || world.Battery < 30 ? UnloadAndRecharge() : fail()]
                - s.@do?[!world.Timeout && world.Battery >= 30 ? Sort() : fail()]);
        }

        status WaitForTimeout()
        {
            var s = timeout.Begin();
            return timeout.End(s
                + s.@do?[MoveBoth("start", "stow")]
                + s.@do?[WaitFor(!world.Timeout)]);
        }

        status UnloadAndRecharge()
        {
            var s = recharge.Begin();
            return recharge.End(s
                + s.@do?[parts[0].IsRunning || world.Holding ? Unload() : done()]
                + s.@do?[MoveBoth("dock", "stow")]
                + s.@do?[Charge()]);
        }

        status Unload()
        {
            var s = parts[0].Begin();
            return parts[0].End(s
                + s.@do?[NavigateTo("reject_bin")]
                + s.@do?[Release()]);
        }

        status Sort()
        {
            var s = main.Begin();
            return main.End(s
                + s.@do?[PickFromFeeder()]
                + s.@do?[Identify()]
                + s.@do?[UpdateBonus()]
                + s.@do?[PutIntoBin()]);
        }

        // 詰まっていないフィーダーにブロックがあればそこへ（A が先）. なければ A で待つ
        status PickFromFeeder()
        {
            var s = feederChoice.Begin();
            return feederChoice.End(s
                - s.@do?[picks[0].IsRunning || world.Block[0] && !world.Jam[0] ? picks[0].Step("feeder_a", "feeder_a_button", 0) : fail()]
                - s.@do?[picks[1].IsRunning || world.Block[1] && !world.Jam[1] ? picks[1].Step("feeder_b", "feeder_b_button", 1) : fail()]
                - s.@do?[picks[2].Step("feeder_a", "feeder_a_button", 0)]);
        }

        status Identify()
        {
            var s = identify.Begin();
            return identify.End(s
                + s.@do?[DetectColor()]
                + s.@do?[lookAgain.IsRunning || world.Color == "unknown" ? LookAgain() : done()]);
        }

        status LookAgain()
        {
            var s = lookAgain.Begin();
            return lookAgain.End(s
                + s.@do?[MoveArm("rotate")]
                + s.@do?[DetectColor()]
                + s.@do?[lookTwice.IsRunning || world.Color == "unknown" ? LookTwice() : done()]);
        }

        status LookTwice()
        {
            var s = lookTwice.Begin();
            return lookTwice.End(s
                + s.@do?[MoveArm("rotate")]
                + s.@do?[DetectColor()]);
        }

        // ボーナス色が変わると、審判がボーナス箱を空にする
        status UpdateBonus()
        {
            if (world.Bonus == world.LastBonus) return done();
            world.LastBonus = world.Bonus;
            world.Count[4] = 0;
            return done();
        }

        status PutIntoBin()
        {
            var s = binChoice.Begin();
            return binChoice.End(s
                - s.@do?[places[4].IsRunning || world.Color == world.Bonus && world.Count[4] < 4 ? places[4].Step("bonus_bin", 4, 4) : fail()]
                - s.@do?[places[0].IsRunning || world.Color == "red" ? places[0].Step("red_bin", 0, 8) : fail()]
                - s.@do?[places[1].IsRunning || world.Color == "green" ? places[1].Step("green_bin", 1, 8) : fail()]
                - s.@do?[places[2].IsRunning || world.Color == "blue" ? places[2].Step("blue_bin", 2, 8) : fail()]
                - s.@do?[places[3].IsRunning || world.Color == "yellow" ? places[3].Step("yellow_bin", 3, 8) : fail()]
                - s.@do?[places[5].Reject()]);
        }

        status Match()
        {
            if (world.Emergency) return fail();
            var s = choice.Begin();
            return choice.End(s
                - s.@do?[world.Phase == "setup" ? Prepare() : fail()]
                - s.@do?[auto.IsRunning || world.Phase == "auto" ? auto.IsRunning || !world.AutoDone ? Autonomous() : done() : fail()]
                - s.@do?[park.IsRunning || world.Phase == "endgame" ? park.IsRunning || !world.Parked ? Park() : done() : fail()]
                - s.@do?[world.Phase == "teleop" ? Teleop() : fail()]);
        }

        status Prepare()
        {
            world.AutoDone = false;
            world.Parked = false;
            return done();
        }

        status Autonomous()
        {
            var s = auto.Begin();
            return auto.End(s
                + s.@do?[NavigateTo("auto_spot_1")]
                + s.@do?[DetectTarget()]
                + s.@do?[Aim()]
                + s.@do?[Shoot()]
                + s.@do?[NavigateTo("auto_ball")]
                + s.@do?[Grasp()]
                + s.@do?[NavigateTo("auto_spot_2")]
                + s.@do?[DetectTarget()]
                + s.@do?[Aim()]
                + s.@do?[Shoot()]
                + s.@do?[FinishAutonomous()]);
        }

        status FinishAutonomous()
        {
            world.AutoDone = true;
            return done();
        }

        status Park()
        {
            var s = park.Begin();
            return park.End(s
                + s.@do?[NavigateTo("park")]
                + s.@do?[FinishParking()]);
        }

        status FinishParking()
        {
            world.Parked = true;
            return done();
        }

        status Teleop()
        {
            var s = teleopChoice.Begin();
            return teleopChoice.End(s
                - s.@do?[world.Battery >= 30 ? ScoreOrWait() : fail()]
                - s.@do?[Recharge()]);
        }

        status ScoreOrWait()
        {
            var s = ballOrCenter.Begin();
            return ballOrCenter.End(s
                - s.@do?[PickUpAndScore()]
                - s.@do?[NavigateTo("center")]);
        }

        status PickUpAndScore()
        {
            var s = ballAndScore.Begin();
            return ballAndScore.End(s
                + s.@do?[PickUpAny()]
                + s.@do?[Score()]);
        }

        status PickUpAny()
        {
            var s = ballChoice.Begin();
            return ballChoice.End(s
                - s.@do?[PickUp(0, "zone_1")]
                - s.@do?[PickUp(1, "zone_2")]
                - s.@do?[PickUp(2, "zone_3")]
                - s.@do?[PickUp(3, "zone_4")]
                - s.@do?[PickUp(4, "zone_5")]
                - s.@do?[PickUp(5, "zone_6")]);
        }

        status PickUp(int index, string zone)
        {
            if (!parts[index].IsRunning && !world.Ball[index]) return fail();
            var s = parts[index].Begin();
            return parts[index].End(s
                + s.@do?[NavigateTo(zone)]
                + s.@do?[Grasp()]
                + s.@do?[ForgetBall(index)]);
        }

        status Score()
        {
            var s = score.Begin();
            return score.End(s
                + s.@do?[NavigateTo("shooting_spot")]
                + s.@do?[DetectTarget()]
                + s.@do?[Aim()]
                + s.@do?[Shoot()]);
        }

        static status WaitFor(bool isMet) => isMet ? done() : cont();

        status NavigateTo(string place)
        {
            if (goal.IsNew(tick, place)) goal.Id = robot.Navigate(place);
            return Finish(ref goal, robot.GetNavigation(goal.Id));
        }

        status MoveArm(string pose)
        {
            if (armGoal.IsNew(tick, pose)) armGoal.Id = robot.MoveArm(pose);
            return Finish(ref armGoal, robot.GetArm(armGoal.Id));
        }

        status Aim()
        {
            if (armGoal.IsNew(tick, "")) armGoal.Id = robot.Aim(world.Target);
            return Finish(ref armGoal, robot.GetArm(armGoal.Id));
        }

        static status Finish(ref Goal goal, GoalStatus status)
        {
            if (status == GoalStatus.Running) return cont();
            goal.Name = null;
            return status == GoalStatus.Succeeded ? done() : fail();
        }

        // 両方が終わるまで待つ. 終わったほうは送り直さない
        status MoveBoth(string place, string pose)
        {
            if (goal.IsNew(tick, place)) goal.Id = robot.Navigate(place);
            if (armGoal.IsNew(tick, pose)) armGoal.Id = robot.MoveArm(pose);
            var navigation = robot.GetNavigation(goal.Id);
            var arm = robot.GetArm(armGoal.Id);
            if (navigation == GoalStatus.Running || arm == GoalStatus.Running) return cont();
            goal.Name = null;
            armGoal.Name = null;
            return navigation == GoalStatus.Succeeded && arm == GoalStatus.Succeeded ? done() : fail();
        }

        status Charge()
        {
            if (world.Battery < 90)
            {
                robot.SetCharging(true);
                return cont();
            }
            robot.SetCharging(false);
            return done();
        }

        status Grasp()
        {
            for (var i = 0; i < 3; i++)
            {
                if (robot.Grasp()) return done();
            }
            return fail();
        }

        status Release()
        {
            robot.Release();
            return done();
        }

        status Shoot()
        {
            robot.Shoot();
            return done();
        }

        status DetectTarget()
        {
            world.Target = robot.LitTarget;
            return done();
        }

        status DetectColor()
        {
            world.Color = robot.DetectColor();
            return done();
        }

        // 送ったゴール. 前の tick に続けて待っていなければ送り直す
        struct Goal
        {
            public int Id;
            public string Name;
            int lastTick;

            public bool IsNew(int tick, string name)
            {
                var isNew = Name == null || lastTick + 1 != tick || !ReferenceEquals(Name, name);
                lastTick = tick;
                Name = name;
                return isNew;
            }
        }

        // Seq・Sel の外からは動いているかが見えないので、結果を覚える
        abstract class Resumable
        {
            readonly ScenarioRobot owner;
            int lastTick;
            bool isRunning;

            protected Resumable(ScenarioRobot owner) => this.owner = owner;

            public bool IsRunning => isRunning && lastTick + 1 == owner.tick;

            protected void Resume(Comp comp)
            {
                if (lastTick + 1 != owner.tick) comp.Reset();
                lastTick = owner.tick;
            }

            public status End(status result)
            {
                isRunning = result.running;
                return result;
            }
        }

        sealed class Steps : Resumable
        {
            readonly Seq seq = new Seq();

            public Steps(ScenarioRobot owner) : base(owner)
            {
            }

            public Seq Begin()
            {
                Resume(seq);
                return seq.Repeat();
            }
        }

        sealed class Choice : Resumable
        {
            readonly Sel sel = new Sel();

            public Choice(ScenarioRobot owner) : base(owner)
            {
            }

            public Sel Begin()
            {
                Resume(sel);
                return sel.Repeat();
            }
        }

        // フィーダーへ行ってブロックをつかむ. 詰まっていたら横のボタンを押して直す
        sealed class Pick
        {
            readonly ScenarioRobot owner;
            readonly RobotWorld world;
            readonly Steps steps;
            readonly Steps unjam;

            public Pick(ScenarioRobot owner)
            {
                this.owner = owner;
                world = owner.world;
                steps = new Steps(owner);
                unjam = new Steps(owner);
            }

            public bool IsRunning => steps.IsRunning;

            public status Step(string feeder, string button, int index)
            {
                var s = steps.Begin();
                return steps.End(s
                    + s.@do?[owner.MoveBoth(feeder, "pick")]
                    + s.@do?[unjam.IsRunning || world.Jam[index] ? Unjam(feeder, button, index) : done()]
                    // 待っている間に詰まったら、やり直す
                    + s.@do?[world.Jam[index] ? fail() : WaitFor(world.Block[index])]
                    + s.@do?[owner.Grasp()]
                    + s.@do?[WaitFor(world.Holding)]);
            }

            status Unjam(string feeder, string button, int index)
            {
                var s = unjam.Begin();
                return unjam.End(s
                    + s.@do?[owner.NavigateTo(button)]
                    + s.@do?[owner.MoveArm("press")]
                    + s.@do?[WaitFor(!world.Jam[index])]
                    + s.@do?[owner.MoveBoth(feeder, "pick")]);
            }
        }

        // 箱へ運んで入れる. 満杯なら取り替えてから入れる. 運んでいる間に落としたらやめる
        sealed class Place
        {
            readonly ScenarioRobot owner;
            readonly RobotWorld world;
            readonly Steps steps;
            readonly Steps carry;
            readonly Steps swap;

            public Place(ScenarioRobot owner)
            {
                this.owner = owner;
                world = owner.world;
                steps = new Steps(owner);
                carry = new Steps(owner);
                swap = new Steps(owner);
            }

            public bool IsRunning => steps.IsRunning;

            public status Step(string bin, int index, int capacity)
            {
                var s = steps.Begin();
                return steps.End(s
                    + s.@do?[world.Holding ? Carry(bin, index, capacity) : fail()]
                    + s.@do?[owner.Release()]
                    + s.@do?[CountUp(index)]
                    + s.@do?[WaitFor(!world.Holding)]);
            }

            public status Reject()
            {
                var s = steps.Begin();
                return steps.End(s
                    + s.@do?[world.Holding ? owner.MoveBoth("reject_bin", "place") : fail()]
                    + s.@do?[owner.Release()]
                    + s.@do?[WaitFor(!world.Holding)]);
            }

            status Carry(string bin, int index, int capacity)
            {
                var s = carry.Begin();
                return carry.End(s
                    + s.@do?[owner.MoveBoth(bin, "place")]
                    + s.@do?[swap.IsRunning || world.Count[index] >= capacity ? Swap(bin, index) : done()]);
            }

            status Swap(string bin, int index)
            {
                var s = swap.Begin();
                return swap.End(s
                    + s.@do?[owner.MoveArm("take_bin")]
                    + s.@do?[owner.NavigateTo("bin_storage")]
                    + s.@do?[owner.MoveArm("put_bin")]
                    + s.@do?[WaitFor(world.Spare)]
                    + s.@do?[owner.MoveArm("take_bin")]
                    + s.@do?[owner.NavigateTo(bin)]
                    + s.@do?[owner.MoveArm("put_bin")]
                    + s.@do?[owner.MoveArm("place")]
                    + s.@do?[Clear(index)]);
            }

            status CountUp(int index)
            {
                world.Count[index]++;
                return done();
            }

            status Clear(int index)
            {
                world.Count[index] = 0;
                return done();
            }
        }
    }
}
