using UnityEngine;

namespace Kodama.Tests
{
    // RunnerAction が [KodamaInject] と同じ方法で受け取り、呼び出しを数える
    sealed class RunnerProbe : MonoBehaviour
    {
        public Status Result = Status.Running;
        public int Starts;
        public int Ticks;
        public int Halts;
    }
}
