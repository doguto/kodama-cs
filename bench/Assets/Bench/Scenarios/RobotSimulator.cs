using System;
using System.Collections.Generic;

namespace Bench
{
    public enum Rule
    {
        Shooter,
        Relay,
        Collector,
        Sorter,
        Match,
    }

    public enum GoalStatus
    {
        Running,
        Succeeded,
        Canceled,
    }

    // センサと審判の値を、トピックの代わりに受け取る
    public interface ISensorReceiver
    {
        void Set(string key, bool value);
        void Set(string key, int value);
        void Set(string key, string value);
    }

    // C++ 版の bench/src/scenarios/robot.cpp と同じ模擬ロボットと競技場. どのライブラリも同じものを使う
    public sealed class RobotSimulator
    {
        // 1 試合 3 分（1 tick = 10 ms）
        const long MatchTicks = 18000;
        const int Black = 4;
        const int Unknown = 5;
        const int BonusBin = 4;

        static readonly int[] blockColors = { 0, 1, 2, 3, 4, 1, 0, 3, 2, 0, 1 };
        static readonly string[] bins = { "red_bin", "green_bin", "blue_bin", "yellow_bin", "bonus_bin" };
        static readonly int[] binCapacity = { 8, 8, 8, 8, 4 };
        static readonly string[] feeders = { "feeder_a", "feeder_b" };
        static readonly string[] buttons = { "feeder_a_button", "feeder_b_button" };
        static readonly int[] feedPeriod = { 50, 80 };
        static readonly int[] jamPeriod = { 700, 900 };
        static readonly string[] phaseNames = { "setup", "auto", "teleop", "endgame" };
        static readonly string[] colorNames = { "red", "green", "blue", "yellow", "black", "unknown" };
        static readonly string[] collectorZones = { "zone_a", "zone_b", "zone_c", "zone_d" };
        static readonly string[] collectorBalls = { "ball_a", "ball_b", "ball_c", "ball_d" };
        static readonly string[] matchZones = { "zone_1", "zone_2", "zone_3", "zone_4", "zone_5", "zone_6" };
        static readonly string[] matchBalls = { "ball_1", "ball_2", "ball_3", "ball_4", "ball_5", "ball_6" };

        // 各地点まで移動にかかる tick 数
        static readonly Dictionary<string, int>[] distances =
        {
            new Dictionary<string, int>(),
            new Dictionary<string, int> { ["checkpoint1"] = 20, ["checkpoint2"] = 25, ["checkpoint3"] = 20, ["goal"] = 15, ["start"] = 30 },
            new Dictionary<string, int> { ["zone_a"] = 12, ["zone_b"] = 16, ["zone_c"] = 20, ["zone_d"] = 24, ["goal"] = 15, ["dock"] = 20 },
            new Dictionary<string, int>
            {
                ["feeder_a"] = 12, ["feeder_b"] = 16, ["feeder_a_button"] = 14, ["feeder_b_button"] = 18, ["red_bin"] = 10, ["green_bin"] = 14,
                ["blue_bin"] = 18, ["yellow_bin"] = 22, ["bonus_bin"] = 16, ["reject_bin"] = 8, ["bin_storage"] = 20, ["dock"] = 20, ["start"] = 15,
            },
            new Dictionary<string, int>
            {
                ["auto_spot_1"] = 20, ["auto_ball"] = 15, ["auto_spot_2"] = 15, ["zone_1"] = 10, ["zone_2"] = 14, ["zone_3"] = 18, ["zone_4"] = 12,
                ["zone_5"] = 16, ["zone_6"] = 20, ["shooting_spot"] = 15, ["center"] = 8, ["dock"] = 20, ["park"] = 20,
            },
        };

        readonly Rule rule;
        long tick;

        ActionServer navigation = ActionServer.Create();
        string destination;
        string position = "start";
        ActionServer arm = ActionServer.Create();
        int aiming;
        int turret;
        string pose = "";

        readonly HashSet<string> items = new HashSet<string>();
        int carried;
        int heldColor;
        int nextColor;
        int graspAttempts;

        readonly bool[] isJammed = new bool[2];
        readonly int[] filled = new int[5];
        int grasped;
        // 運んでいる途中でブロックが落ちる tick. 0 は落ちない
        long dropAt;
        int detections;
        int bonus;
        int spares = 3;
        bool isCarryingSpare;
        bool isTimeout;

        bool isCharging;
        int battery = 100;
        int lit;
        bool isEmergency;
        bool isBlocked;
        int phase;

        public RobotSimulator(Rule rule) => this.rule = rule;

        public int Score { get; private set; }
        public int LitTarget => lit;

        public int Navigate(string goal)
        {
            // 走り出したら充電は止まる
            isCharging = false;
            destination = goal;
            if (goal == position) return navigation.SendGoal(1);
            if (rule == Rule.Sorter)
            {
                for (var feeder = 0; feeder < 2; feeder++)
                {
                    if (position == feeders[feeder] && goal == buttons[feeder] || position == buttons[feeder] && goal == feeders[feeder])
                    {
                        return navigation.SendGoal(3);
                    }
                }
            }
            return navigation.SendGoal(distances[(int)rule].TryGetValue(goal, out var distance) ? distance : 10);
        }

        public GoalStatus GetNavigation(int id) => navigation.GetStatus(id);
        public void CancelNavigation(int id) => navigation.Cancel(id);

        public int Aim(int target)
        {
            aiming = target;
            pose = "";
            return arm.SendGoal(6);
        }

        public int MoveArm(string goal)
        {
            pose = goal;
            return arm.SendGoal(5);
        }

        public GoalStatus GetArm(int id) => arm.GetStatus(id);
        public void CancelArm(int id) => arm.Cancel(id);

        public void SetCharging(bool value) => isCharging = value;

        // 1 回おきに滑って失敗する
        public bool Grasp()
        {
            if (++graspAttempts % 2 == 1) return false;
            if (rule == Rule.Sorter)
            {
                var feeder = Array.IndexOf(feeders, position);
                if (feeder >= 0 && isJammed[feeder]) return false;
            }
            if (!items.Remove(position)) return false;
            carried++;
            if (rule == Rule.Sorter)
            {
                heldColor = blockColors[nextColor++ % blockColors.Length];
                // 13 個に 1 個は、運ぶ途中で落ちる
                if (++grasped % 13 == 0) dropAt = tick + 15;
            }
            return true;
        }

        public void Release()
        {
            if (carried == 0) return;
            carried--;
            if (rule != Rule.Sorter)
            {
                if (position == "goal") Score++;
                return;
            }
            dropAt = 0;
            var bin = Array.IndexOf(bins, position);
            if (bin >= 0)
            {
                if (filled[bin] >= binCapacity[bin]) return;
                filled[bin]++;
                if (bin == BonusBin) Score += heldColor == bonus ? 2 : 0;
                else if (bin == heldColor) Score++;
                return;
            }
            if (position == "reject_bin" && heldColor == Black) Score++;
        }

        public void Shoot()
        {
            if (carried == 0) return;
            carried--;
            if (turret == lit) Score++;
        }

        // 色分けでは 7 回に 1 回認識できない
        public string DetectColor()
            => rule == Rule.Sorter && ++detections % 7 == 0 ? colorNames[Unknown] : colorNames[heldColor];

        // 競技場を 1 tick 進める
        public void Step()
        {
            tick++;
            var t = tick;
            switch (rule)
            {
                case Rule.Shooter:
                    isEmergency = t % 3000 >= 1500 && t % 3000 < 1550;
                    lit = (int)(t / 500 % 3);
                    if (carried == 0 && t % 40 == 0) carried = 1;
                    break;
                case Rule.Relay:
                    isBlocked = t % 230 < 20;
                    if (t % 100 == 0) items.Add("start");
                    break;
                case Rule.Collector:
                    for (var zone = 0; zone < 4; zone++)
                    {
                        if (t % (400 + 50 * zone) == 0) items.Add(collectorZones[zone]);
                    }
                    break;
                case Rule.Sorter:
                    StepSorter(t);
                    break;
                case Rule.Match:
                    StepMatch(t);
                    break;
            }

            // 電池は 10 tick に 1 減り、充電中は 3 増える
            if (t % 10 == 0) battery = Math.Min(100, Math.Max(0, battery + (isCharging && position == "dock" ? 3 : -1)));

            if (navigation.Step(isBlocked)) position = destination;
            if (arm.Step(false))
            {
                turret = aiming;
                if (rule == Rule.Sorter) FinishPose();
            }
        }

        void StepSorter(long t)
        {
            isEmergency = t % 5000 >= 2500 && t % 5000 < 2550;
            isTimeout = t % 7000 >= 6000 && t % 7000 < 6100;
            for (var feeder = 0; feeder < 2; feeder++)
            {
                if (t % jamPeriod[feeder] == 0) isJammed[feeder] = true;
                if (!isJammed[feeder] && t % feedPeriod[feeder] == 0) items.Add(feeders[feeder]);
            }
            // ボーナス色が変わると、審判がボーナス箱を空にする
            if (t % 1000 == 0)
            {
                bonus = (int)(t / 1000 % 4);
                filled[BonusBin] = 0;
            }
            if (t % 1500 == 0) spares = 3;
            if (dropAt != 0 && t == dropAt)
            {
                carried = 0;
                dropAt = 0;
            }
        }

        void StepMatch(long t)
        {
            var inMatch = t % MatchTicks;
            if (inMatch == 0)
            {
                carried = 1;
                items.Add("auto_ball");
            }
            phase = inMatch < 200 ? 0 : inMatch < 1700 ? 1 : inMatch < 16500 ? 2 : 3;
            isEmergency = t % 9000 >= 4500 && t % 9000 < 4600;
            isBlocked = t % 310 < 40;
            lit = (int)(t / 500 % 3);
            for (var zone = 0; zone < 6; zone++)
            {
                if (t % 400 == 60 * zone) items.Add(matchZones[zone]);
            }
        }

        // アームの姿勢合わせが終わったときの、色分けの競技場の変化
        void FinishPose()
        {
            switch (pose)
            {
                case "press":
                {
                    var feeder = Array.IndexOf(buttons, position);
                    if (feeder >= 0) isJammed[feeder] = false;
                    break;
                }
                case "take_bin":
                    if (position == "bin_storage" && spares > 0 && !isCarryingSpare)
                    {
                        spares--;
                        isCarryingSpare = true;
                    }
                    break;
                case "put_bin":
                {
                    var bin = Array.IndexOf(bins, position);
                    if (!isCarryingSpare || bin < 0) break;
                    filled[bin] = 0;
                    isCarryingSpare = false;
                    break;
                }
            }
        }

        public void Publish(ISensorReceiver receiver)
        {
            switch (rule)
            {
                case Rule.Shooter:
                    receiver.Set("emergency", isEmergency);
                    receiver.Set("loaded", carried > 0);
                    break;
                case Rule.Relay:
                    receiver.Set("time_up", tick % MatchTicks >= 17000);
                    receiver.Set("baton", items.Contains("start"));
                    receiver.Set("green", tick / 60 % 2 == 0);
                    break;
                case Rule.Collector:
                    receiver.Set("battery", battery);
                    PublishItems(receiver, collectorBalls, collectorZones);
                    break;
                case Rule.Sorter:
                    receiver.Set("emergency", isEmergency);
                    receiver.Set("timeout", isTimeout);
                    receiver.Set("block_a", items.Contains("feeder_a"));
                    receiver.Set("block_b", items.Contains("feeder_b"));
                    receiver.Set("jam_a", isJammed[0]);
                    receiver.Set("jam_b", isJammed[1]);
                    receiver.Set("holding", carried > 0);
                    receiver.Set("bonus", colorNames[bonus]);
                    receiver.Set("spare", spares > 0);
                    receiver.Set("battery", battery);
                    break;
                case Rule.Match:
                    receiver.Set("emergency", isEmergency);
                    receiver.Set("phase", phaseNames[phase]);
                    receiver.Set("battery", battery);
                    PublishItems(receiver, matchBalls, matchZones);
                    break;
            }
        }

        void PublishItems(ISensorReceiver receiver, string[] keys, string[] places)
        {
            for (var i = 0; i < keys.Length; i++)
            {
                receiver.Set(keys[i], items.Contains(places[i]));
            }
        }

        // ゴールを 1 つずつ受け付ける. 新しいゴールは前のゴールを置き換える
        struct ActionServer
        {
            int id;
            int remaining;
            GoalStatus status;

            public static ActionServer Create() => new ActionServer { status = GoalStatus.Canceled };

            public int SendGoal(int duration)
            {
                remaining = duration;
                status = GoalStatus.Running;
                return ++id;
            }

            public GoalStatus GetStatus(int goal) => goal == id ? status : GoalStatus.Canceled;

            public void Cancel(int goal)
            {
                if (goal == id && status == GoalStatus.Running) status = GoalStatus.Canceled;
            }

            public bool Step(bool isPaused)
            {
                if (status != GoalStatus.Running || isPaused || --remaining > 0) return false;
                status = GoalStatus.Succeeded;
                return true;
            }
        }
    }
}
