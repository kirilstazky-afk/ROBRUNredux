using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public class CustomBulletTracers : IDisposable
    {
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

        private readonly Canvas _canvas;
        private readonly GameDetector _detector;
        private readonly AudioShotDetector _audio;
        private readonly Random _rng = new Random();
        private double _last;

        public CustomBulletTracers(Canvas canvas, GameDetector detector, AudioShotDetector audio)
        {
            _canvas = canvas;
            _detector = detector;
            _audio = audio;
        }

        public void Update(double nowMs)
        {
            var s = AppSettings.Current;
            if (!s.EnableTracers || !_detector.IsGameForeground()) return;
            if ((GetAsyncKeyState(0x01) & 0x8000) == 0) return;
            if (s.TracerRequireAudio && !_audio.WasShotRecently()) return;
            if (nowMs - _last < s.TracerFireIntervalMs) return;
            _last = nowMs;

            Color color;
            try { color = (Color)ColorConverter.ConvertFromString(s.TracerColorHex); }
            catch { color = Colors.DodgerBlue; }

            double w = SystemParameters.PrimaryScreenWidth, h = SystemParameters.PrimaryScreenHeight;
            var line = new Line
            {
                X1 = w * 0.72 + _rng.Next(-10, 11),
                Y1 = h * 0.85,
                X2 = w / 2 + _rng.Next(-6, 7),
                Y2 = h / 2 + _rng.Next(-6, 7),
                Stroke = new SolidColorBrush(color),
                StrokeThickness = s.TracerThickness,
                StrokeEndLineCap = PenLineCap.Round
            };
            _canvas.Children.Add(line);

            var fade = new DoubleAnimation(0.9, 0, TimeSpan.FromMilliseconds(s.TracerTrailMs));
            fade.Completed += (_, _) => _canvas.Children.Remove(line);
            line.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        public void Dispose() => _canvas.Children.Clear();
    }
}
