using System;
using System.Diagnostics;

namespace ROBRUNRedux
{
    public class FpsBooster
    {
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private double _lastRenderMs;
        private int _frameCount;
        private double _fpsWindowStartMs;
        private int _currentFps;

        public int CurrentOverlayFps => _currentFps;
        public double ElapsedSeconds => _sw.Elapsed.TotalSeconds;

        public bool CanRender(int targetFps)
        {
            if (targetFps <= 0) targetFps = 60;
            double minIntervalMs = 1000.0 / targetFps;
            double now = _sw.Elapsed.TotalMilliseconds;

            if (now - _lastRenderMs < minIntervalMs)
                return false;

            return true;
        }

        public void MarkFrame(double nowMs)
        {
            _lastRenderMs = nowMs;
            _frameCount++;

            if (nowMs - _fpsWindowStartMs >= 1000.0)
            {
                _currentFps = _frameCount;
                _frameCount = 0;
                _fpsWindowStartMs = nowMs;
            }
        }
    }
}
