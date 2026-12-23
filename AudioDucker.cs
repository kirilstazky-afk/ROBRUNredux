using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ROBRUNRedux
{
    public static class AudioDucker
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
            [PreserveSig] int GetDevice(string pwstrId, out IMMDevice device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
                [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IntPtr properties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr audioSessionGuid, uint streamFlags, out IAudioSessionControl sessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr audioSessionGuid, uint streamFlags, out ISimpleAudioVolume audioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);
            [PreserveSig] int RegisterSessionNotification(IntPtr sessionNotification);
            [PreserveSig] int UnregisterSessionNotification(IntPtr sessionNotification);
            [PreserveSig] int RegisterDuckNotification(string sessionId, IntPtr duckNotification);
            [PreserveSig] int UnregisterDuckNotification(IntPtr duckNotification);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int sessionCount);
            [PreserveSig] int GetSession(int sessionCount, out IAudioSessionControl session);
        }

        [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);
            [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);
            [PreserveSig] int GetGroupingParam(out Guid pRetVal);
            [PreserveSig] int SetGroupingParam(ref Guid overrideGuid, ref Guid eventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr newNotifications);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr newNotifications);
        }

        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);
            [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string value, ref Guid eventContext);
            [PreserveSig] int GetGroupingParam(out Guid pRetVal);
            [PreserveSig] int SetGroupingParam(ref Guid overrideGuid, ref Guid eventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr newNotifications);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr newNotifications);
            [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetProcessId(out uint pRetVal);
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference(bool optOut);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float fLevel, ref Guid eventContext);
            [PreserveSig] int GetMasterVolume(out float pfLevel);
            [PreserveSig] int SetMute(bool bMute, ref Guid eventContext);
            [PreserveSig] int GetMute(out bool pbMute);
        }

        private static readonly List<ISimpleAudioVolume> _gameVolumes = new List<ISimpleAudioVolume>();
        private static DateTime _lastScan = DateTime.MinValue;
        private static bool _isMuted;
        private static DateTime _unmuteAt = DateTime.MinValue;
        private static readonly Guid EventContext = Guid.Empty;

        public static void EnsureSession()
        {
            if ((DateTime.UtcNow - _lastScan).TotalMilliseconds < 800) return;
            _lastScan = DateTime.UtcNow;

            try
            {
                var gamePids = GameDetector.GetGameProcessIds();
                if (gamePids.Count == 0)
                {
                    _gameVolumes.Clear();
                    return;
                }

                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                int hr = enumerator.GetDefaultAudioEndpoint(0, 0, out IMMDevice device);
                if (hr != 0 || device == null) return;

                Guid iid = typeof(IAudioSessionManager2).GUID;
                hr = device.Activate(ref iid, 23, IntPtr.Zero, out object mgrObj);
                if (hr != 0 || mgrObj == null) return;

                var mgr = (IAudioSessionManager2)mgrObj;
                if (mgr.GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum) != 0) return;
                if (sessionEnum.GetCount(out int count) != 0) return;

                _gameVolumes.Clear();

                for (int i = 0; i < count; i++)
                {
                    if (sessionEnum.GetSession(i, out IAudioSessionControl session) != 0 || session == null)
                        continue;

                    if (session is IAudioSessionControl2 ctrl2)
                    {
                        if (ctrl2.GetProcessId(out uint pid) == 0 && gamePids.Contains(pid))
                        {
                            if (session is ISimpleAudioVolume vol)
                                _gameVolumes.Add(vol);
                        }
                    }
                }
            }
            catch { }
        }

        public static void DuckBriefly(int milliseconds = 130)
        {
            EnsureSession();
            try
            {
                foreach (var vol in _gameVolumes)
                    vol.SetMute(true, ref EventContext);

                _isMuted = true;
                _unmuteAt = DateTime.UtcNow.AddMilliseconds(milliseconds);
            }
            catch { }
        }

        public static void UpdateMuteState()
        {
            if (!_isMuted) return;
            if (DateTime.UtcNow >= _unmuteAt) Restore();
        }

        public static void Restore()
        {
            try
            {
                foreach (var vol in _gameVolumes)
                    vol.SetMute(false, ref EventContext);
            }
            catch { }
            _isMuted = false;
        }

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_NODEFAULT = 0x0002;
        private const uint SND_MEMORY = 0x0004;

        [DllImport("winmm.dll", SetLastError = true)]
        private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

        private static byte[] _wavDefault;
        private static byte[] _wavRedux;
        private static GCHandle _pinDefault;
        private static GCHandle _pinRedux;

        public static void InitWavs()
        {
            if (_wavDefault != null && _wavRedux != null) return;

            _wavDefault = GenerateGunshotWav(false);
            _wavRedux = GenerateSuppressedWav();

            _pinDefault = GCHandle.Alloc(_wavDefault, GCHandleType.Pinned);
            _pinRedux = GCHandle.Alloc(_wavRedux, GCHandleType.Pinned);
        }

        public static void PlayDefault()
        {
            InitWavs();
            PlaySound(_pinDefault.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }

        public static void PlayRedux()
        {
            InitWavs();
            PlaySound(_pinRedux.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }

        public static void Stop()
        {
            try { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
        }

        public static void Shutdown()
        {
            Restore();
            Stop();
            if (_pinDefault.IsAllocated) _pinDefault.Free();
            if (_pinRedux.IsAllocated) _pinRedux.Free();
        }

        private static byte[] GenerateGunshotWav(bool enhanced)
        {
            const int sampleRate = 44100;
            int durationMs = enhanced ? 200 : 110;
            int samples = sampleRate * durationMs / 1000;

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            int dataSize = samples * 2;

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);

            var rnd = new Random(42);
            double low = 0;

            for (int i = 0; i < samples; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-t * 34.0);
                if (t < 0.0015) env *= t / 0.0015;

                double noise = rnd.NextDouble() * 2 - 1;
                low = low * 0.45 + noise * 0.55;
                double s = low * env * 0.9;

                short pcm = (short)(Math.Clamp(s, -1.0, 1.0) * 28000);
                bw.Write(pcm);
            }

            return ms.ToArray();
        }

        private static byte[] GenerateSuppressedWav()
        {
            const int sampleRate = 44100;
            const int durationMs = 240;
            int samples = sampleRate * durationMs / 1000;

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            int dataSize = samples * 2;

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);

            var rnd = new Random(1337);
            double low = 0;
            double low2 = 0;

            for (int i = 0; i < samples; i++)
            {
                double t = (double)i / sampleRate;

                double click = 0;
                if (t < 0.012)
                    click = Math.Sin(2 * Math.PI * 2600 * t) * Math.Exp(-t * 380) * 0.45;

                double thumpEnv = Math.Exp(-t * 16.0);
                double thump = Math.Sin(2 * Math.PI * (68 * Math.Exp(-t * 6) + 38) * t) * thumpEnv * 0.85;

                double noise = rnd.NextDouble() * 2 - 1;
                low = low * 0.75 + noise * 0.25;
                low2 = low2 * 0.55 + low * 0.45;
                double hissEnv = Math.Exp(-t * 20.0) * (1.0 - Math.Exp(-t * 90.0));
                double hiss = low2 * hissEnv * 1.1;

                double s = Math.Clamp((click + thump + hiss) * 0.85, -1.0, 1.0);
                short pcm = (short)(s * 29000);
                bw.Write(pcm);
            }

            return ms.ToArray();
        }
    }
}
