using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ROBRUNRedux
{
    public static class FpsBooster
    {
        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern uint TimeBeginPeriod(uint uMilliseconds);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern uint TimeEndPeriod(uint uMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetPriorityClass(IntPtr hProcess, uint dwPriorityClass);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessPriorityBoost(IntPtr hProcess, bool bDisablePriorityBoost);

        private const uint HIGH_PRIORITY_CLASS = 0x00000080;
        private const uint NORMAL_PRIORITY_CLASS = 0x00000020;

        private static bool _timerSet;
        private static bool _enabled;

        public static void Enable()
        {
            if (_enabled) return;
            _enabled = true;

            try
            {
                if (!_timerSet)
                {
                    TimeBeginPeriod(1);
                    _timerSet = true;
                }

                ApplyGamePriority(HIGH_PRIORITY_CLASS);
                DisableGameDvrRegistry();
                SetGpuPreferenceRegistry();
                EnableHagsRegistry();
            }
            catch { }
        }

        public static void Disable()
        {
            if (!_enabled) return;
            _enabled = false;

            try
            {
                if (_timerSet)
                {
                    TimeEndPeriod(1);
                    _timerSet = false;
                }

                ApplyGamePriority(NORMAL_PRIORITY_CLASS);
            }
            catch { }
        }

        public static void Refresh()
        {
            if (!_enabled) return;
            try { ApplyGamePriority(HIGH_PRIORITY_CLASS); } catch { }
        }

        public static void Shutdown() => Disable();

        private static bool IsGameName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.Equals("ROB_RUN", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.Equals("RobRun", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.Equals("ROBRUN", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.Equals("RobRun-Win64-Shipping", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.Equals("RobRunGame", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.Equals("win64_shipping", StringComparison.OrdinalIgnoreCase)) return true;
            if (name.IndexOf("RobRun", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static void ApplyGamePriority(uint priorityClass)
        {
            try
            {
                foreach (var proc in Process.GetProcesses())
                {
                    try
                    {
                        if (IsGameName(proc.ProcessName))
                        {
                            SetPriorityClass(proc.Handle, priorityClass);
                            SetProcessPriorityBoost(proc.Handle, true);
                        }
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }
            }
            catch { }
        }

        private static void DisableGameDvrRegistry()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"System\GameConfigStore", writable: true))
                {
                    if (key != null)
                    {
                        key.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                        key.SetValue("GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                        key.SetValue("GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                        key.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord);
                        key.SetValue("GameDVR_EFSEFeatureFlags", 0, RegistryValueKind.DWord);
                    }
                }

                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\GameDVR", writable: true))
                {
                    if (key != null)
                    {
                        key.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);
                        key.SetValue("HistoricalCaptureEnabled", 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        private static void SetGpuPreferenceRegistry()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\DirectX\UserGpuPreferences");
                if (key == null) return;

                string[] exes =
                {
                    "ROB_RUN.exe",
                    "RobRun.exe",
                    "RobRun-Win64-Shipping.exe",
                    "RobRunGame.exe"
                };

                foreach (var exe in exes)
                    key.SetValue(exe, "GpuPreference=2;", RegistryValueKind.String);
            }
            catch { }
        }

        private static void EnableHagsRegistry()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", writable: true);
                if (key == null) return;

                key.SetValue("HwSchMode", 2, RegistryValueKind.DWord);
            }
            catch { }
        }
    }
}
