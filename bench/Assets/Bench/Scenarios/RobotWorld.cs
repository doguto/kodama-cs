using System;

namespace Bench
{
    // Kodama 以外のライブラリで、葉と条件が読み書きする値. センサの値とツリーの状態
    public sealed class RobotWorld : ISensorReceiver
    {
        public readonly RobotSimulator Robot;

        public bool Emergency;
        public bool Loaded;
        public bool TimeUp;
        public bool Baton;
        public bool Green;
        public bool Timeout;
        public readonly bool[] Block = new bool[2];
        public readonly bool[] Jam = new bool[2];
        public bool Holding;
        public string Bonus = "";
        public bool Spare;
        public int Battery = 100;
        public string Phase = "";
        public readonly bool[] Ball = new bool[6];

        public int Target;
        public string Color = "";
        // 赤・緑・青・黄・ボーナスの箱に入れた数
        public readonly int[] Count = new int[5];
        public string LastBonus = "";
        public bool AutoDone;
        public bool Parked;

        public bool IsChanged;

        public RobotWorld(RobotSimulator robot) => Robot = robot;

        public void Set(string key, bool value)
        {
            switch (key)
            {
                case "emergency": Write(ref Emergency, value); break;
                case "loaded": Write(ref Loaded, value); break;
                case "time_up": Write(ref TimeUp, value); break;
                case "baton": Write(ref Baton, value); break;
                case "green": Write(ref Green, value); break;
                case "timeout": Write(ref Timeout, value); break;
                case "block_a": Write(ref Block[0], value); break;
                case "block_b": Write(ref Block[1], value); break;
                case "jam_a": Write(ref Jam[0], value); break;
                case "jam_b": Write(ref Jam[1], value); break;
                case "holding": Write(ref Holding, value); break;
                case "spare": Write(ref Spare, value); break;
                default:
                {
                    var suffix = key["ball_".Length];
                    Write(ref Ball[suffix >= 'a' ? suffix - 'a' : suffix - '1'], value);
                    break;
                }
            }
        }

        public void Set(string key, int value)
        {
            if (key != "battery") throw new ArgumentException(key);
            Write(ref Battery, value);
        }

        public void Set(string key, string value)
        {
            if (key == "bonus") Write(ref Bonus, value);
            else Write(ref Phase, value);
        }

        void Write<T>(ref T field, T value) where T : IEquatable<T>
        {
            if (field.Equals(value)) return;
            field = value;
            IsChanged = true;
        }
    }
}
