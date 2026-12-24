using System;

namespace Kodama.Tests
{
    // ランダムなツリーを作る. 同じ seed なら同じツリー
    sealed class FuzzTreeGenerator
    {
        public const int KeyCount = 4;

        static readonly string[] patterns = { "S", "F", "RS", "RRS", "RF", "R", "SRF", "RRRRS", "FS" };
        static readonly string[] syncPatterns = { "S", "F", "SF", "FS", "SSF" };

        // Edit Mode のテストの間は時刻が進まないので、すぐ切れるものと切れないものだけ. 時間の経過は TimeTests で確かめる
        static readonly int[] milliseconds = { 0, 1000000 };

        readonly Random random;
        int nextId;

        public FuzzTreeGenerator(int seed) => random = new Random(seed);

        public FuzzNode Generate(int depth)
        {
            var node = new FuzzNode { Key = random.Next(KeyCount), SourceKey = -1 };
            var choice = depth == 0 ? 0 : random.Next(16);
            if (choice < 5)
            {
                var leaf = random.Next(12);
                if (leaf < 5)
                {
                    node.Kind = FuzzKind.FuzzAction;
                    node.Id = nextId++;
                    node.Pattern = patterns[random.Next(patterns.Length)];
                }
                else if (leaf < 6)
                {
                    node.Kind = FuzzKind.FuzzWriter;
                }
                else if (leaf < 9)
                {
                    node.Kind = FuzzKind.Script;
                    node.Parameter = random.Next(-1, 2);
                    if (random.Next(2) == 0) node.SourceKey = random.Next(KeyCount);
                }
                else if (leaf < 10)
                {
                    node.Kind = random.Next(2) == 0 ? FuzzKind.AlwaysSuccess : FuzzKind.AlwaysFailure;
                }
                else
                {
                    node.Kind = FuzzKind.FuzzSyncAction;
                    node.Id = nextId++;
                    node.Pattern = syncPatterns[random.Next(syncPatterns.Length)];
                }
                return node;
            }

            var isControl = choice < 11;
            node.Kind = isControl ? (FuzzKind)random.Next((int)FuzzKind.Sequence, (int)FuzzKind.Inverter) : (FuzzKind)random.Next((int)FuzzKind.Inverter, (int)FuzzKind.While + 1);
            var childCount = isControl ? random.Next(1, 5) : 1;
            switch (node.Kind)
            {
                case FuzzKind.Parallel:
                    node.Parameter = random.Next(-1, 2);
                    node.SecondParameter = Math.Min(random.Next(3), childCount);
                    break;
                case FuzzKind.ParallelAll:
                    node.Parameter = random.Next(-1, 2);
                    break;
                case FuzzKind.IfElse:
                    childCount = 2;
                    break;
                case FuzzKind.Switch2:
                    childCount = 3;
                    // SecondParameter が 1 なら、キーではなく Parameter の値で分ける
                    node.Parameter = random.Next(-1, 2);
                    node.SecondParameter = random.Next(2);
                    break;

                // While を無限にすると、すぐ終わる子のとき 1 tick の中で回り続ける
                case FuzzKind.Repeat:
                case FuzzKind.Retry:
                case FuzzKind.While:
                    node.Parameter = random.Next(1, 4);
                    node.SecondParameter = random.Next(2);
                    break;
                case FuzzKind.If:
                    node.SecondParameter = random.Next(2);
                    break;
                case FuzzKind.Timeout:
                case FuzzKind.Delay:
                    node.Parameter = milliseconds[random.Next(milliseconds.Length)];
                    break;
            }
            if (node.Kind == FuzzKind.If || node.Kind == FuzzKind.While || node.Kind == FuzzKind.IfElse)
            {
                node.Condition = new FuzzCondition
                {
                    Form = random.Next(FuzzCondition.FormCount),
                    Key = random.Next(KeyCount),
                    OtherKey = random.Next(KeyCount),
                    Literal = random.Next(2) == 0 ? -1 : 1,
                };
            }

            for (var i = 0; i < childCount; i++)
            {
                node.Children.Add(Generate(depth - 1));
            }
            return node;
        }
    }
}
