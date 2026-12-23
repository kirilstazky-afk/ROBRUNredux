using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    public partial class OverlayWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern IntPtr GetWindowLongPtr32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern IntPtr SetWindowLongPtr32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
            IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLongPtr32(hWnd, nIndex);

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
            IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLongPtr32(hWnd, nIndex, dwNewLong);

        private readonly DispatcherTimer _timer;
        private IntPtr _hwnd = IntPtr.Zero;

        private readonly CloudSky _sky = new CloudSky();
        private readonly WriteableBitmap _skyBitmap;

        private double _startTime;
        private bool _lastGameActive;
        private long _lastFpsRefresh;
        private bool _prevLmbDown;

        private struct Tracer
        {
            public double X1, Y1, X2, Y2;
            public double CreatedMs;
            public double DurationMs;
            public Color Color;
            public double Width;
        }

        private readonly List<Tracer> _tracers = new List<Tracer>();

        public OverlayWindow()
        {
            InitializeComponent();

            AudioDucker.InitWavs();

            _skyBitmap = new WriteableBitmap(CloudSky.GW, CloudSky.GH, 96, 96, PixelFormats.Pbgra32, null);
            SkyImage.Source = _skyBitmap;

            Settings.Changed += OnSettingsChanged;

            Loaded += (_, __) =>
            {
                ForceTopmost();
                _startTime = Environment.TickCount64 / 1000.0;
                _lastGameActive = GameDetector.IsGameActive();
                RedrawCrosshair();
            };

            SizeChanged += (_, __) => RedrawCrosshair();

            Closed += (_, __) =>
            {
                Settings.Changed -= OnSettingsChanged;
                _timer?.Stop();
                AudioDucker.Shutdown();
            };

            _timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(33) // ~30 FPS для оверлея — плавно и без нагрузки
            };
            _timer.Tick += OnTick;
            _timer.Start();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            _hwnd = new WindowInteropHelper(this).Handle;
            IntPtr ex = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
            long style = ex.ToInt64() | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(style));

            ForceTopmost();
        }

        private void ForceTopmost()
        {
            if (_hwnd != IntPtr.Zero)
            {
                SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
        }

        private void OnSettingsChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                ForceTopmost();
                RedrawCrosshair();
            }));
        }

        private void OnTick(object sender, EventArgs e)
        {
            ForceTopmost();
            AudioDucker.UpdateMuteState();

            if (Settings.FpsBoostEnabled &&
                (Environment.TickCount64 - _lastFpsRefresh) > 1000)
            {
                _lastFpsRefresh = Environment.TickCount64;
                FpsBooster.Refresh();
            }

            bool gameActive = GameDetector.IsGameActive();
            if (gameActive != _lastGameActive)
            {
                _lastGameActive = gameActive;
                RedrawCrosshair();
            }

            bool showOverlay = Settings.OverlayEnabled && (gameActive || Settings.SkyEnabled);

            if (!showOverlay)
            {
                SkyImage.Visibility = Visibility.Collapsed;
                CrosshairCanvas.Visibility = Visibility.Collapsed;
                TracerCanvas.Visibility = Visibility.Collapsed;
                return;
            }

            SkyImage.Visibility = Visibility.Visible;
            CrosshairCanvas.Visibility = Settings.CrosshairEnabled ? Visibility.Visible : Visibility.Collapsed;
            TracerCanvas.Visibility = Visibility.Visible;

            double nowSec = Environment.TickCount64 / 1000.0 - _startTime;

            // Небо
            if (Settings.SkyEnabled)
                _sky.Update(_skyBitmap, nowSec);

            // Детект выстрела (ЛКМ) для звука и трассеров
            bool lmbDown = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            if (lmbDown && !_prevLmbDown && gameActive)
            {
                if (Settings.SoundReduxEnabled)
                {
                    AudioDucker.DuckBriefly(130);
                    AudioDucker.PlayRedux();
                }

                if (Settings.TracersEnabled)
                    SpawnTracer(nowSec);
            }
            _prevLmbDown = lmbDown;

            RedrawTracers(nowSec);
        }

        private void SpawnTracer(double nowSec)
        {
            double w = TracerCanvas.ActualWidth;
            double h = TracerCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            double cx = w / 2.0;
            double cy = h / 2.0;

            double angle = (new Random().NextDouble() - 0.5) * 0.35;
            double len = Settings.TracersLength;

            _tracers.Add(new Tracer
            {
                X1 = cx + 6,
                Y1 = cy + 8,
                X2 = cx + 6 + Math.Cos(angle) * len,
                Y2 = cy + 8 + Math.Sin(angle) * len,
                CreatedMs = nowSec * 1000.0,
                DurationMs = Settings.TracersDurationMs,
                Color = Settings.TracersColor,
                Width = Settings.TracersWidth
            });
        }

        private void RedrawTracers(double nowSec)
        {
            TracerCanvas.Children.Clear();
            if (_tracers.Count == 0) return;

            double nowMs = nowSec * 1000.0;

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

                TracerCanvas.Children.Add(new Line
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

        private void RedrawCrosshair()
        {
            CrosshairCanvas.Children.Clear();

            if (!Settings.CrosshairEnabled) return;

            double w = CrosshairCanvas.ActualWidth;
            double h = CrosshairCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;

            double cx = w / 2.0;
            double cy = h / 2.0;

            Color color = Settings.CrosshairColor;
            color.A = (byte)Math.Clamp(255.0 * Settings.CrosshairOpacity, 0, 255);

            double size = Settings.CrosshairSize;
            double thickness = Settings.CrosshairThickness;
            double gap = Settings.CrosshairGap;
            int style = Settings.CrosshairStyle;

            if (style == 0)
            {
                DrawDot(cx, cy, size, color);
            }
            else if (style == 1)
            {
                DrawCross(cx, cy, size, thickness, gap, color);
            }
            else if (style == 2)
            {
                DrawCross(cx, cy, size, thickness, gap, color);
                DrawDot(cx, cy, Math.Max(2.0, thickness * 1.8), color);
            }
            else if (style == 3)
            {
                DrawCircle(cx, cy, size, thickness, color);
            }
        }

        private void DrawLine(Canvas canvas, double x1, double y1, double x2, double y2, double thickness, Color color)
        {
            double opacity = color.A / 255.0;

            if (Settings.CrosshairOutline)
            {
                canvas.Children.Add(new Line
                {
                    X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + 2.0,
                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,
                    Opacity = opacity
                });
            }

            canvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Flat,
                StrokeEndLineCap = PenLineCap.Flat
            });
        }

        private void DrawDot(double cx, double cy, double diameter, Color color)
        {
            double r = diameter / 2.0;
            double opacity = color.A / 255.0;

            if (Settings.CrosshairOutline)
            {
                var outline = new Ellipse
                {
                    Width = diameter + 2.0,
                    Height = diameter + 2.0,
                    Fill = Brushes.Black,
                    Opacity = opacity
                };
                Canvas.SetLeft(outline, cx - r - 1.0);
                Canvas.SetTop(outline, cy - r - 1.0);
                CrosshairCanvas.Children.Add(outline);
            }

            var dot = new Ellipse
            {
                Width = diameter,
                Height = diameter,
                Fill = new SolidColorBrush(color)
            };
            Canvas.SetLeft(dot, cx - r);
            Canvas.SetTop(dot, cy - r);
            CrosshairCanvas.Children.Add(dot);
        }

        private void DrawCross(double cx, double cy, double size, double thickness, double gap, Color color)
        {
            DrawLine(CrosshairCanvas, cx, cy - gap - size, cx, cy - gap, thickness, color);
            DrawLine(CrosshairCanvas, cx, cy + gap, cx, cy + gap + size, thickness, color);
            DrawLine(CrosshairCanvas, cx - gap - size, cy, cx - gap, cy, thickness, color);
            DrawLine(CrosshairCanvas, cx + gap, cy, cx + gap + size, cy, thickness, color);
        }

        private void DrawCircle(double cx, double cy, double diameter, double thickness, Color color)
        {
            double opacity = color.A / 255.0;
            double outerSize = diameter + thickness;

            if (Settings.CrosshairOutline)
            {
                var outline = new Ellipse
                {
                    Width = outerSize + 2.0,
                    Height = outerSize + 2.0,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + 2.0,
                    Opacity = opacity
                };
                Canvas.SetLeft(outline, cx - outerSize / 2.0 - 1.0);
                Canvas.SetTop(outline, cy - outerSize / 2.0 - 1.0);
                CrosshairCanvas.Children.Add(outline);
            }

            var circle = new Ellipse
            {
                Width = outerSize,
                Height = outerSize,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = thickness
            };
            Canvas.SetLeft(circle, cx - outerSize / 2.0);
            Canvas.SetTop(circle, cy - outerSize / 2.0);
            CrosshairCanvas.Children.Add(circle);
        }
    }
}
