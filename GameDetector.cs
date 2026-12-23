using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ROBRUNRedux
{
    public static class GameDetector
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int pid);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        private static readonly string[] ProcessNames =
        {
            "ROB_RUN", "RobRun", "ROBRUN",
            "RobRun-Win64-Shipping", "RobRunGame", "win64_shipping"
        };

        public static bool IsGameActive()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;

                GetWindowThreadProcessId(fg, out int pid);
                if (pid == 0) return false;

                using var proc = Process.GetProcessById(pid);
                string name = proc.ProcessName;

                foreach (var p in ProcessNames)
                    if (name.Equals(p, StringComparison.OrdinalIgnoreCase))
                        return true;

                var sb = new StringBuilder(256);
                GetWindowText(fg, sb, sb.Capacity);
                string title = sb.ToString();

                return title.Contains("ROB RUN", StringComparison.OrdinalIgnoreCase)
                    || title.Contains("ROBRUN", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        public static HashSet<uint> GetGameProcessIds()
        {
            var result = new HashSet<uint>();
            try
            {
                foreach (var proc in Process.GetProcesses())
                {
                    try
                    {
                        string name = proc.ProcessName;
                        bool match = false;
                        foreach (var p in ProcessNames)
                        {
                            if (name.Equals(p, StringComparison.OrdinalIgnoreCase))
                            {
                                match = true;
                                break;
                            }
                        }
                        if (!match && name.IndexOf("RobRun", StringComparison.OrdinalIgnoreCase) >= 0)
                            match = true;
                        if (match) result.Add((uint)proc.Id);
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }
            }
            catch { }

            return result;
        }
    }
}
