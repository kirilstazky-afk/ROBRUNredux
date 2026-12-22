using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ROBRUNRedux
{
    public class GameDetector
    {
        private static readonly string[] ProcessNames =
        {
            "ROBRUN", "RobRun", "ROBRUN-Win64-Shipping", "ROBRUNClient", "RobRunClient"
        };

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        public bool IsGameForeground()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return false;

                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0) return false;

                using var proc = Process.GetProcessById((int)pid);
                string name = proc.ProcessName;

                foreach (var n in ProcessNames)
                {
                    if (name.Equals(n, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }

            return false;
        }

        public IntPtr GetGameWindowHandle()
        {
            try
            {
                foreach (var n in ProcessNames)
                {
                    var processes = Process.GetProcessesByName(n);
                    foreach (var p in processes)
                    {
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero)
                                return p.MainWindowHandle;
                        }
                        catch { }
                    }
                }
            }
            catch { }

            return IntPtr.Zero;
        }
    }
}
