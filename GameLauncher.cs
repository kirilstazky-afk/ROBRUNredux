using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace ROBRUNRedux
{
    public static class GameLauncher
    {
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);

        public static bool LaunchOrFocus(out string message)
        {
            try
            {
                foreach (var p in Process.GetProcesses())
                {
                    if (p.ProcessName.StartsWith("ROBRUN", StringComparison.OrdinalIgnoreCase)
                        && !p.ProcessName.Equals("ROBRUNRedux", StringComparison.OrdinalIgnoreCase)
                        && p.MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(p.MainWindowHandle, 9);
                        SetForegroundWindow(p.MainWindowHandle);
                        message = "ROB RUN уже запущен";
                        return true;
                    }
                }

                string path = AppSettings.Current.RobRunExePath;
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo(path)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(path)
                    });
                    message = "ROB RUN запускается";
                    return true;
                }
                message = "Выбери ROBRUN.exe";
            }
            catch (Exception ex) { message = "Ошибка запуска: " + ex.Message; }
            return false;
        }
    }
}
