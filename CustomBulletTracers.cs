using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public class CustomBulletTracers
    {
        private readonly Canvas _canvas;
        private readonly List<Tracer> _tracers = new List<Tracer>();
        private readonly Random _rng = new Random(1337);

        private struct Tracer
        {
            public double X1, Y1, X2, Y2;
            public double CreatedMs;
            public double DurationMs;
            public Color Color;
            public double Width;
        }

        public CustomBulletTracers(Canvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        public void Clear()
        {
            _tracers.Clear();
            _canvas.Children.Clear();
        }

        public void Spawn(double nowMs)
        {
            if (!Settings.TracersEnabled) return;
            if (!GameDetector.IsGameActive()) return;

            double w = _canvas.ActualWidth;
            double h = _canvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            double cx = w / 2.0;
            double cy = h / 2.0;

            double angle = (_rng.NextDouble() - 0.5) * 0.35;
            double len = Settings.TracersLength;

            _tracers.Add(new Tracer
            {
                X1 = cx + 6,
                Y1 = cy + 8,
                X2 = cx + 6 + Math.Cos(angle) * len,
                Y2 = cy + 8 + Math.Sin(angle) * len,
                CreatedMs = nowMs,
                DurationMs = Settings.TracersDurationMs,
                Color = Settings.TracersColor,
                Width = Settings.TracersWidth
            });
        }

        public void Render(double nowMs)
        {
            _canvas.Children.Clear();

            if (_tracers.Count == 0) return;

            for (int i = _tracers.Count - 1; i >= 0; i--)
            {
                var tr = _tracers[i];
                double age = nowMs - tr.CreatedMs;

                if (age > tr.DurationMs)
                {
                    _tracers.RemoveAt(i);
                    continue;
                }

                double k = 1.0 - age / tr.DurationMs;
                Color c = tr.Color;
                c.A = (byte)Math.Clamp(255.0 * k, 0, 255);

                _canvas.Children.Add(new Line
                {
                    X1 = tr.X1,
                    Y1 = tr.Y1,
                    X2 = tr.X2,
                    Y2 = tr.Y2,
                    Stroke = new SolidColorBrush(c),
                    StrokeThickness = tr.Width * (0.5 + 0.5 * k),
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
        }
    }
}
