using System.Text;

namespace Kodama.Tests
{
    // 葉と条件の振る舞い. kodama と参照実装で同じものを使い、呼ばれた順を Log に残す
    sealed class FuzzRecorder
    {
        public readonly StringBuilder Log = new StringBuilder();
        int written;

        // pattern の step 番目の結果. S は Success、F は Failure、R は Running
        public Status Tick(int id, string pattern, ref int step)
        {
            var result = pattern[step++ % pattern.Length];
            Log.Append($"t{id}{result} ");
            return result == 'S' ? Status.Success : result == 'F' ? Status.Failure : Status.Running;
        }

        public bool Guard(int value)
        {
            Log.Append($"g{value} ");
            return value > 0;
        }

        // FuzzWriter が書く値
        public int GetNextValue() => ++written % 3 - 1;
    }
}
