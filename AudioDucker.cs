using System;
using System.Collections.Generic;
using System.Diagnostics;
using NAudio.CoreAudioApi;

namespace ROBRUNRedux
{
    public class AudioDucker : IDisposable
    {
        private readonly MMDeviceEnumerator _enumerator = new MMDeviceEnumerator();
        private readonly HashSet<string> _excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ROBRUN", "RobRun", "ROBRUN-Win64-Shipping", "ROBRUNClient", "RobRunClient",
            "ROBRUNRedux"
        };

        private bool _disposed;

        public void SetExternalAppsVolume(float volume)
        {
            if (_disposed) return;
            volume = Math.Clamp(volume, 0.05f, 1.0f);

            try
            {
                using var device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                var sessions = device.AudioSessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    try
                    {
                        if (session.IsSystemSoundsSession) continue;

                        string name = GetProcessName(session);
                        if (string.IsNullOrEmpty(name) || _excluded.Contains(name))
                            continue;

                        session.SimpleAudioVolume.Volume = volume;
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static string GetProcessName(AudioSessionControl session)
        {
            try
            {
                uint pid = session.GetProcessID;
                if (pid == 0) return null;
                using var p = Process.GetProcessById((int)pid);
                return p.ProcessName;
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
            try { SetExternalAppsVolume(1.0f); } catch { }
            _enumerator?.Dispose();
        }
    }
}
