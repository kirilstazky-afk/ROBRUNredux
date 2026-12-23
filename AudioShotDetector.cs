using System;
using NAudio.Wave;

namespace ROBRUNRedux
{
    /// <summary>
    /// Слушает системный звук (WASAPI loopback) и определяет выстрелы по всплеску громкости.
    /// </summary>
    public class AudioShotDetector : IDisposable
    {
        public event Action ShotDetected;

        private WasapiLoopbackCapture _capture;
        private bool _running;
        private DateTime _lastShot = DateTime.MinValue;

        /// <summary>Порог амплитуды (0..1). Всё выше — считается выстрелом.</summary>
        public float Threshold { get; set; } = 0.35f;

        /// <summary>Минимальный интервал между выстрелами (мс).</summary>
        public int CooldownMs { get; set; } = 80;

        public bool IsRunning => _running;

        public void Start()
        {
            if (_running) return;

            try
            {
                _capture = new WasapiLoopbackCapture();
                _capture.DataAvailable += OnDataAvailable;
                _capture.StartRecording();
                _running = true;
            }
            catch
            {
                _running = false;
            }
        }

        public void Stop()
        {
            if (!_running) return;

            try
            {
                if (_capture != null)
                {
                    _capture.DataAvailable -= OnDataAvailable;
                    _capture.StopRecording();
                    _capture.Dispose();
                }
            }
            catch { }

            _capture = null;
            _running = false;
        }

        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            if (e.Buffer == null || e.BytesRecorded < 4) return;

            float maxPeak = 0;
            var format = _capture?.WaveFormat;

            if (format != null && format.Encoding == WaveFormatEncoding.IeeeFloat && format.BitsPerSample == 32)
            {
                for (int i = 0; i + 3 < e.BytesRecorded; i += 4)
                {
                    float sample = BitConverter.ToSingle(e.Buffer, i);
                    float abs = Math.Abs(sample);
                    if (abs > maxPeak) maxPeak = abs;
                }
            }
            else if (format != null && format.BitsPerSample == 16)
            {
                for (int i = 0; i + 1 < e.BytesRecorded; i += 2)
                {
                    short sample = BitConverter.ToInt16(e.Buffer, i);
                    float abs = Math.Abs(sample / 32768f);
                    if (abs > maxPeak) maxPeak = abs;
                }
            }

            if (maxPeak >= Threshold)
            {
                var now = DateTime.UtcNow;
                if ((now - _lastShot).TotalMilliseconds >= CooldownMs)
                {
                    _lastShot = now;
                    ShotDetected?.Invoke();
                }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
