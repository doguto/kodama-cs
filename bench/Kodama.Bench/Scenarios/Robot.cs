using System;
using System.Collections.Generic;

namespace Kodama.Bench
{
    // 模擬のロボットと競技場. C++ 版の bench/src/scenarios/robot.cpp と同じ動き
    sealed class Robot
    {
        // 1 試合 3 分（1 tick = 10 ms）
        const long MatchTicks = 18000;

        // 色分けのフィーダーに届くブロックの色の順番. 0〜3 は赤・緑・青・黄、4 は黒の不良品
        static readonly int[] blockColors = { 0, 1, 2, 3, 4, 1, 0, 3, 2, 0, 1 };
        const int Black = 4;
        const int Unknown = 5;
        static readonly string[] colorNames = { "red", "green", "blue", "yellow", "black", "unknown" };

        // 色の箱とボーナス箱. 並びは色と同じ
        static readonly string[] bins = { "red_bin", "green_bin", "blue_bin", "yellow_bin", "bonus_bin" };
        static readonly int[] binCapacities = { 8, 8, 8, 8, 4 };
        const int BonusBin = 4;

        // フィーダーと、横のリセットボタン. ブロックが届く間隔と、詰まる間隔
        static readonly string[] feeders = { "feeder_a", "feeder_b" };
        static readonly string[] buttons = { "feeder_a_button", "feeder_b_button" };
        static readonly int[] feedPeriods = { 50, 80 };
        static readonly int[] jamPeriods = { 700, 900 };

        static readonly string[] phaseNames = { "setup", "auto", "teleop", "endgame" };

        readonly Rule rule;

        // 各地点まで移動にかかる tick 数
        readonly Dictionary<string, int> distances;

        // 場所ごとに、物（玉・ブロック・バトン）が置いてあるか
        readonly Dictionary<string, bool> items = new Dictionary<string, bool>();

        readonly ActionServer navigation = new ActionServer();
        readonly ActionServer arm = new ActionServer();
        long tick;
        string destination;
        string position = "start";
        long aiming;
        long turret;
        string pose;
        int carried;
        int heldColor;
        int nextColor;
        int graspAttempts;
        bool charging;
        long battery = 100;
        bool emergency;
        bool blocked;
        int phase;

        // 色分け
        readonly bool[] jammed = new bool[2];
        readonly int[] filled = new int[5];
        int grasped;
        long dropAt; // 運んでいる途中でブロックが落ちる tick. 0 は落ちない
        int detections;
        int bonus;
        int spares = 3;
        bool carryingSpare;
        bool timeout;

        public long LitTarget { get; private set; }

        public int Score { get; private set; }

        public Robot(Rule rule)
        {
            this.rule = rule;
            distances = rule switch
            {
                Rule.Relay => new Dictionary<string, int>
                {
                    ["checkpoint1"] = 20, ["checkpoint2"] = 25, ["checkpoint3"] = 20, ["goal"] = 15, ["start"] = 30,
                },
                Rule.Collector => new Dictionary<string, int>
                {
                    ["zone_a"] = 12, ["zone_b"] = 16, ["zone_c"] = 20, ["zone_d"] = 24, ["goal"] = 15, ["dock"] = 20,
                },
                Rule.Sorter => new Dictionary<string, int>
                {
                    ["feeder_a"] = 12, ["feeder_b"] = 16, ["feeder_a_button"] = 14, ["feeder_b_button"] = 18,
                    ["red_bin"] = 10, ["green_bin"] = 14, ["blue_bin"] = 18, ["yellow_bin"] = 22, ["bonus_bin"] = 16,
                    ["reject_bin"] = 8, ["bin_storage"] = 20, ["dock"] = 20, ["start"] = 15,
                },
                Rule.Match => new Dictionary<string, int>
                {
                    ["auto_spot_1"] = 20, ["auto_ball"] = 15, ["auto_spot_2"] = 15,
                    ["zone_1"] = 10, ["zone_2"] = 14, ["zone_3"] = 18, ["zone_4"] = 12, ["zone_5"] = 16, ["zone_6"] = 20,
                    ["shooting_spot"] = 15, ["center"] = 8, ["dock"] = 20, ["park"] = 20,
                },
                _ => new Dictionary<string, int>(),
            };
        }

        public long Navigate(string goal)
        {
            // 走り出したら充電は止まる
            charging = false;
            destination = goal;
            // もうそこにいれば、すぐ着く
            if (goal == position) return navigation.SendGoal(1);
            // フィーダーと横のリセットボタンの間は近い
            if (rule == Rule.Sorter)
            {
                for (var feeder = 0; feeder < feeders.Length; feeder++)
                {
                    if (position == feeders[feeder] && goal == buttons[feeder]) return navigation.SendGoal(3);
                    if (position == buttons[feeder] && goal == feeders[feeder]) return navigation.SendGoal(3);
                }
            }
            return navigation.SendGoal(distances.TryGetValue(goal, out var distance) ? distance : 10);
        }

        public Status GetNavigationStatus(long goalId) => navigation.GetStatus(goalId);

        public void CancelNavigation(long goalId) => navigation.Cancel(goalId);

        public long Aim(long target)
        {
            aiming = target;
            pose = null;
            return arm.SendGoal(6);
        }

        public long MoveArm(string pose)
        {
            this.pose = pose;
            return arm.SendGoal(5);
        }

        public Status GetArmStatus(long goalId) => arm.GetStatus(goalId);

        public void CancelArm(long goalId) => arm.Cancel(goalId);

        public void SetCharging(bool charging) => this.charging = charging;

        // 1 回おきに滑って失敗する. 物がなければ失敗
        public bool Grasp()
        {
            if (++graspAttempts % 2 == 1) return false;
            // 詰まっているフィーダーからは取れない
            if (rule == Rule.Sorter)
            {
                var feeder = Array.IndexOf(feeders, position);
                if (feeder >= 0 && jammed[feeder]) return false;
            }
            if (!HasItem(position)) return false;
            items[position] = false;
            carried++;
            if (rule == Rule.Sorter)
            {
                heldColor = blockColors[nextColor++ % blockColors.Length];
                // 13 個に 1 個は、つかんでから 15 tick 後に落ちる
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
            if (bin < 0)
            {
                if (position == "reject_bin" && heldColor == Black) Score++;
                return;
            }
            // 満杯の箱からはあふれて 0 点
            if (filled[bin] >= binCapacities[bin]) return;
            filled[bin]++;
            if (bin == BonusBin)
            {
                if (heldColor == bonus) Score += 2;
            }
            else if (bin == heldColor)
            {
                Score++;
            }
        }

        public void Shoot()
        {
            if (carried == 0) return;
            carried--;
            if (turret == LitTarget) Score++;
        }

        // つかんでいるブロックの色の名前. 色分けでは 7 回に 1 回 "unknown"
        public string DetectColor()
        {
            if (rule == Rule.Sorter && ++detections % 7 == 0) return colorNames[Unknown];
            return colorNames[heldColor];
        }

        // 競技場を 1 tick 進める
        public void Step()
        {
            tick++;
            switch (rule)
            {
                case Rule.Shooter:
                    emergency = tick % 3000 >= 1500 && tick % 3000 < 1550;
                    LitTarget = tick / 500 % 3;
                    // 40 tick ごとに玉を 1 つ込める
                    if (carried == 0 && tick % 40 == 0) carried = 1;
                    break;
                case Rule.Relay:
                    blocked = tick % 230 < 20;
                    if (tick % 100 == 0) items["start"] = true;
                    break;
                case Rule.Collector:
                    if (tick % 400 == 0) items["zone_a"] = true;
                    if (tick % 450 == 0) items["zone_b"] = true;
                    if (tick % 500 == 0) items["zone_c"] = true;
                    if (tick % 550 == 0) items["zone_d"] = true;
                    break;
                case Rule.Sorter:
                    StepSorter();
                    break;
                case Rule.Match:
                    StepMatch();
                    break;
            }

            // 電池は 10 tick に 1 減り、充電場所で充電している間は 3 増える
            if (tick % 10 == 0) battery = Math.Clamp(battery + (charging && position == "dock" ? 3 : -1), 0, 100);

            if (navigation.Step(blocked)) position = destination;
            if (arm.Step(false))
            {
                turret = aiming;
                if (rule == Rule.Sorter) FinishPose();
            }
        }

        void StepSorter()
        {
            emergency = tick % 5000 >= 2500 && tick % 5000 < 2550;
            timeout = tick % 7000 >= 6000 && tick % 7000 < 6100;
            for (var feeder = 0; feeder < feeders.Length; feeder++)
            {
                if (tick % jamPeriods[feeder] == 0) jammed[feeder] = true;
                // 詰まっている間はブロックが届かない
                if (!jammed[feeder] && tick % feedPeriods[feeder] == 0) items[feeders[feeder]] = true;
            }
            // ボーナス色が変わるとき、審判がボーナス箱を空にする
            if (tick % 1000 == 0)
            {
                bonus = (int)(tick / 1000 % 4);
                filled[BonusBin] = 0;
            }
            if (tick % 1500 == 0) spares = 3;
            if (dropAt != 0 && tick == dropAt)
            {
                carried = 0;
                dropAt = 0;
            }
        }

        void StepMatch()
        {
            var matchTick = tick % MatchTicks;
            if (matchTick == 0)
            {
                // 玉を 1 つ積んでおき、自動フェーズで拾う玉を置く
                carried = 1;
                items["auto_ball"] = true;
            }
            phase = matchTick < 200 ? 0 : matchTick < 1700 ? 1 : matchTick < 16500 ? 2 : 3;
            emergency = tick % 9000 >= 4500 && tick % 9000 < 4600;
            blocked = tick % 310 < 40;
            LitTarget = tick / 500 % 3;
            for (var zone = 0; zone < 6; zone++)
            {
                if (tick % 400 == 60 * zone) items["zone_" + (zone + 1)] = true;
            }
        }

        // 色分けで、アームの姿勢合わせが終わったときの競技場の変化
        void FinishPose()
        {
            switch (pose)
            {
                case "press":
                    var button = Array.IndexOf(buttons, position);
                    if (button >= 0) jammed[button] = false;
                    break;
                case "take_bin":
                    // 箱の位置で持ち上げるのは満杯の箱で、置き場に戻すだけ
                    if (position == "bin_storage" && spares > 0 && !carryingSpare)
                    {
                        spares--;
                        carryingSpare = true;
                    }
                    break;
                case "put_bin":
                    var bin = Array.IndexOf(bins, position);
                    if (carryingSpare && bin >= 0)
                    {
                        filled[bin] = 0;
                        carryingSpare = false;
                    }
                    break;
            }
        }

        // センサの今の値を blackboard に書く
        public void Publish(Blackboard blackboard)
        {
            switch (rule)
            {
                case Rule.Shooter:
                    blackboard.Set("emergency", emergency);
                    blackboard.Set("loaded", carried > 0);
                    blackboard.Set("lit", LitTarget);
                    break;
                case Rule.Relay:
                    blackboard.Set("time_up", tick % MatchTicks >= 17000);
                    blackboard.Set("baton", HasItem("start"));
                    blackboard.Set("green", tick / 60 % 2 == 0);
                    break;
                case Rule.Collector:
                    blackboard.Set("battery", battery);
                    blackboard.Set("ball_a", HasItem("zone_a"));
                    blackboard.Set("ball_b", HasItem("zone_b"));
                    blackboard.Set("ball_c", HasItem("zone_c"));
                    blackboard.Set("ball_d", HasItem("zone_d"));
                    break;
                case Rule.Sorter:
                    blackboard.Set("emergency", emergency);
                    blackboard.Set("timeout", timeout);
                    blackboard.Set("block_a", HasItem("feeder_a"));
                    blackboard.Set("block_b", HasItem("feeder_b"));
                    blackboard.Set("jam_a", jammed[0]);
                    blackboard.Set("jam_b", jammed[1]);
                    blackboard.Set("holding", carried > 0);
                    blackboard.Set("bonus", colorNames[bonus]);
                    blackboard.Set("spare", spares > 0);
                    blackboard.Set("battery", battery);
                    break;
                case Rule.Match:
                    blackboard.Set("emergency", emergency);
                    blackboard.Set("phase", phaseNames[phase]);
                    blackboard.Set("battery", battery);
                    for (var zone = 1; zone <= 6; zone++)
                    {
                        blackboard.Set("ball_" + zone, HasItem("zone_" + zone));
                    }
                    break;
            }
        }

        bool HasItem(string place) => items.TryGetValue(place, out var exists) && exists;
    }
}
