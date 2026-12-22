using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public class GameDetector
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        // эффекты работают поверх любого окна, кроме самого меню
        public bool IsGameForeground()
        {
            IntPtr window = GetForegroundWindow();
            if (window == IntPtr.Zero) return false;
            GetWindowThreadProcessId(window, out uint pid);
            return pid != Environment.ProcessId;
        }

        public bool BindForeground() => false;

        public IntPtr GetGameWindowHandle() => IsGameForeground() ? GetForegroundWindow() : IntPtr.Zero;
    }
}
