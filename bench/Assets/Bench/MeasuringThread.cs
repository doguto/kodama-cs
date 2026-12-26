using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Bench
{
    // プロセスごと 1 コアに固定すると、Unity のほかのスレッドも同じコアに載って邪魔をするので、計測するスレッドだけを固定する
    static class MeasuringThread
    {
        public static void Pin(int core)
        {
            if (SetThreadAffinityMask(GetCurrentThread(), new UIntPtr(1UL << core)) == UIntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentThread();

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern UIntPtr SetThreadAffinityMask(IntPtr thread, UIntPtr mask);
    }
}
