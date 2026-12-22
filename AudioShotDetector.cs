using System;
using NAudio.Wave;

namespace ROBRUNRedux
{
    public class AudioShotDetector : IDisposable
    {
        private WasapiLoopbackCapture _capture;
        private long _lastPeak = -10000;

        public void Start()
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += OnData;
            _capture.StartRecording();
        }

        private void OnData(object sender, WaveInEventArgs e)
        {
            float peak = 0;
            for (int i = 0; i + 3 < e.BytesRecorded; i += 4)
                peak = Math.Max(peak, Math.Abs(BitConverter.ToSingle(e.Buffer, i)));
            if (peak >= AppSettings.Current.TracerAudioThreshold)
                _lastPeak = Environment.TickCount64;
        }

        public bool WasShotRecently(int ms = 120) => Environment.TickCount64 - _lastPeak <= ms;

        public void Dispose()
        {
            _capture?.StopRecording();
            _capture?.Dispose();
            _capture = null;
        }
    }
}
