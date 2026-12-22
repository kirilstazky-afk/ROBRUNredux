using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NAudio.CoreAudioApi;

namespace ROBRUNRedux
{
    public class AudioDucker : IDisposable
    {
        private readonly MMDeviceEnumerator _enumerator = new MMDeviceEnumerator();
        private readonly HashSet<string> _excludedProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ROBRUN", "RobRun", "ROBRUN-Win64-Shipping", "ROBRUNClient", "RobRunClient",
            "ROBRUNRedux", "Cosmo Redux"
        };

        private float _lastVolume = 1.0f;
        private bool _disposed;

        public void SetExternalAppsVolume(float volume)
        {
            if (_disposed) return;

            volume = Math.Clamp(volume, 0.05f, 1.0f);
            _lastVolume = volume;

            try
            {
                using var device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                var sessions = device.AudioSessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    try
                    {
                        // Пропускаем системные и нашу игру
                        if (session.IsSystemSoundsSession) continue;

                        string processName = GetProcessName(session);
                        if (string.IsNullOrEmpty(processName)) continue;
                        if (_excludedProcessNames.Contains(processName)) continue;

                        // Duck только внешние приложения (Discord, браузер, Spotify и т.д.)
                        session.SimpleAudioVolume.Volume = volume;
                    }
                    catch
                    {
                        // Некоторые сессии могут быть недоступны — игнорируем
                    }
                }
            }
            catch
            {
                // Если CoreAudio недоступен — просто ничего не делаем
            }
        }

        private static string GetProcessName(AudioSessionControl session)
        {
            try
            {
                uint pid = session.GetProcessID;
                if (pid == 0) return null;

                using var process = Process.GetProcessById((int)pid);
                return process.ProcessName;
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // Восстанавливаем громкость при закрытии
            try
            {
                SetExternalAppsVolume(1.0f);
            }
            catch { }

            _enumerator?.Dispose();
        }
    }
}
