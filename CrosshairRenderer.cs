using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ROBRUNRedux
{
    public class CrosshairRenderer : IDisposable
    {
        private const int CURSOR_SHOWING = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CURSORINFO
        {
            public int cbSize, flags;
            public IntPtr hCursor;
            public POINT ptScreenPos;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref CURSORINFO pci);

        private readonly Canvas _canvas;
        private readonly GameDetector _detector;
        private readonly Line _h1, _h2, _v1, _v2, _outlineH1, _outlineH2, _outlineV1, _outlineV2;
        private readonly Ellipse _dot, _ring, _outlineDot;

        public CrosshairRenderer(Canvas canvas, GameDetector detector)
        {
            _canvas = canvas;
            _detector = detector;

            _outlineH1 = MakeLine(true);
            _outlineH2 = MakeLine(true);
            _outlineV1 = MakeLine(true);
            _outlineV2 = MakeLine(true);
            _outlineDot = MakeEllipse(true);

            _h1 = MakeLine(false);
            _h2 = MakeLine(false);
            _v1 = MakeLine(false);
            _v2 = MakeLine(false);
            _dot = MakeEllipse(false);
            _ring = MakeEllipse(false);

            _canvas.Children.Add(_outlineH1);
            _canvas.Children.Add(_outlineH2);
            _canvas.Children.Add(_outlineV1);
            _canvas.Children.Add(_outlineV2);
            _canvas.Children.Add(_outlineDot);
            _canvas.Children.Add(_h1);
            _canvas.Children.Add(_h2);
            _canvas.Children.Add(_v1);
            _canvas.Children.Add(_v2);
            _canvas.Children.Add(_ring);
            _canvas.Children.Add(_dot);
        }

        private static Line MakeLine(bool outline)
        {
            return new Line
            {
                StrokeThickness = outline ? 3 : 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
        }

        private static Ellipse MakeEllipse(bool outline)
        {
            return new Ellipse
            {
                StrokeThickness = outline ? 2.5 : 1.5,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
        }

        public void Update(double dt)
        {
            var s = AppSettings.Current;
            if (!s.EnableCrosshair || !_detector.IsGameForeground())
            {
                HideAll();
                return;
            }

            if (s.CrosshairHideWhenCursor && IsCursorVisible())
            {
                HideAll();
                return;
            }

            double w = SystemParameters.PrimaryScreenWidth;
            double h = SystemParameters.PrimaryScreenHeight;
            double cx = w * 0.5 + s.CrosshairOffsetX;
            double cy = h * 0.5 + s.CrosshairOffsetY;

            Color color = ParseColor(s.CrosshairColorHex);
            double size = Math.Clamp(s.CrosshairSize, 2, 40);
            double thick = Math.Clamp(s.CrosshairThickness, 1, 8);
            double gap = Math.Clamp(s.CrosshairGap, 0, 30);
            double dotSize = Math.Clamp(s.CrosshairDotSize, 0, 10);
            double opacity = Math.Clamp(s.CrosshairOpacity / 100.0, 0.1, 1.0);
            bool outline = s.CrosshairOutline;
            int style = s.CrosshairStyle;

            var brush = new SolidColorBrush(Color.FromArgb((byte)(opacity * 255), color.R, color.G, color.B));
            brush.Freeze();
            var outlineBrush = new SolidColorBrush(Color.FromArgb((byte)(opacity * 200), 0, 0, 0));
            outlineBrush.Freeze();

            HideAll();

            bool showCross = style == 0 || style == 3 || style == 4;
            bool showDot = style == 0 || style == 1 || style == 3;
            bool showCircle = style == 2 || style == 3;

            if (showCross)
            {
                SetLine(_h1, cx - size - gap, cy, cx - gap, cy, thick, brush, outline, _outlineH1, outlineBrush);
                SetLine(_h2, cx + gap, cy, cx + size + gap, cy, thick, brush, outline, _outlineH2, outlineBrush);
                SetLine(_v1, cx, cy - size - gap, cx, cy - gap, thick, brush, outline, _outlineV1, outlineBrush);
                SetLine(_v2, cx, cy + gap, cx, cy + size + gap, thick, brush, outline, _outlineV2, outlineBrush);
            }

            if (showDot && dotSize > 0.1)
            {
                _dot.Width = _dot.Height = dotSize;
                _dot.Fill = brush;
                _dot.Stroke = null;
                Canvas.SetLeft(_dot, cx - dotSize / 2);
                Canvas.SetTop(_dot, cy - dotSize / 2);
                _dot.Visibility = Visibility.Visible;

                if (outline)
                {
                    _outlineDot.Width = _outlineDot.Height = dotSize + 2;
                    _outlineDot.Fill = outlineBrush;
                    _outlineDot.Stroke = null;
                    Canvas.SetLeft(_outlineDot, cx - (dotSize + 2) / 2);
                    Canvas.SetTop(_outlineDot, cy - (dotSize + 2) / 2);
                    _outlineDot.Visibility = Visibility.Visible;
                }
            }

            if (showCircle)
            {
                double ringSize = size * 1.6;
                _ring.Width = _ring.Height = ringSize;
                _ring.Stroke = brush;
                _ring.StrokeThickness = thick;
                _ring.Fill = Brushes.Transparent;
                Canvas.SetLeft(_ring, cx - ringSize / 2);
                Canvas.SetTop(_ring, cy - ringSize / 2);
                _ring.Visibility = Visibility.Visible;
            }
        }

        private static void SetLine(Line line, double x1, double y1, double x2, double y2,
            double thick, Brush brush, bool outline, Line outlineLine, Brush outlineBrush)
        {
            line.X1 = x1; line.Y1 = y1; line.X2 = x2; line.Y2 = y2;
            line.Stroke = brush;
            line.StrokeThickness = thick;
            line.Visibility = Visibility.Visible;

            if (outline)
            {
                outlineLine.X1 = x1; outlineLine.Y1 = y1; outlineLine.X2 = x2; outlineLine.Y2 = y2;
                outlineLine.Stroke = outlineBrush;
                outlineLine.StrokeThickness = thick + 2;
                outlineLine.Visibility = Visibility.Visible;
            }
        }

        private void HideAll()
        {
            _h1.Visibility = _h2.Visibility = _v1.Visibility = _v2.Visibility = Visibility.Collapsed;
            _outlineH1.Visibility = _outlineH2.Visibility = _outlineV1.Visibility = _outlineV2.Visibility = Visibility.Collapsed;
            _dot.Visibility = _ring.Visibility = _outlineDot.Visibility = Visibility.Collapsed;
        }

        private static Color ParseColor(string hex)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return Color.FromRgb(0, 255, 102);
                if (!hex.StartsWith("#")) hex = "#" + hex;
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                return Color.FromRgb(0, 255, 102);
            }
        }

        private static bool IsCursorVisible()
        {
            var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
            return GetCursorInfo(ref ci) && (ci.flags & CURSOR_SHOWING) != 0;
        }

        public void Dispose()
        {
            _canvas.Children.Clear();
        }
    }
}
