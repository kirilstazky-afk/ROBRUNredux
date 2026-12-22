using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ROBRUNRedux
{
    public static class FpsBooster
    {
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

        static bool _on;
        static long _last;
        static object _oldDvr;

        public static void Enable()
        {
            if (_on) return;
            _on = true;
            timeBeginPeriod(1);
            SetDvr(0, true); // отключаем фоновую запись Xbox
            _last = 0;
            Refresh();
        }

        public static void Disable()
        {
            if (!_on) return;
            _on = false;
            timeEndPeriod(1);
            SetPriority(ProcessPriorityClass.Normal);
            SetDvr(_oldDvr, false);
        }

        public static void Refresh()
        {
            if (!_on || Environment.TickCount64 - _last < 3000) return;
            _last = Environment.TickCount64;
            SetPriority(ProcessPriorityClass.High);
        }

        public static void Shutdown() => Disable();

        static void SetPriority(ProcessPriorityClass priority)
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    string n = p.ProcessName.Replace("_", "").Replace(" ", "");
                    if (n.StartsWith("RobRun", StringComparison.OrdinalIgnoreCase) &&
                        p.Id != Environment.ProcessId && !n.EndsWith("Redux", StringComparison.OrdinalIgnoreCase))
                        p.PriorityClass = priority;
                }
                catch { } // нет доступа к процессу
                finally { p.Dispose(); }
            }
        }

        static void SetDvr(object value, bool remember)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", true);
                if (key == null) return;
                if (remember) _oldDvr = key.GetValue("GameDVR_Enabled");
                if (value != null) key.SetValue("GameDVR_Enabled", value, RegistryValueKind.DWord);
            }
            catch { }
        }
    }
}
