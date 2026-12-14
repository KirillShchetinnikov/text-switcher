using System;
using System.Runtime.InteropServices;

public static class Memory {
    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll")]
    static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr minimum, IntPtr maximum);

    public static void Flush() {
        if (Mahou.MahouUI.nomemoryflush) return;
        var trim = new IntPtr(-1);
        SetProcessWorkingSetSize(GetCurrentProcess(), trim, trim);
    }
}
