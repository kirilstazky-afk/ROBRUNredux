using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    public partial class OverlayWindow : Window
    {
        // ---- Win32 ----
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_LAYERED = 0x80000;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        private readonly DispatcherTimer _skyTimer;
        private bool _isGameActive = false;

        public OverlayWindow()
        {
            InitializeComponent();

            Settings.Changed += OnSettingsChanged;

            Loaded += (_, __) =>
            {
                _isGameActive = IsRobRunOrMenuFocused();
                RedrawCrosshair();
                ApplySky();
            };

            SizeChanged += (_, __) =>
            {
                RedrawCrosshair();
                ApplySky();
            };

            _skyTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            _skyTimer.Tick += SkyTimer_Tick;
            _skyTimer.Start();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            ex |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            SetWindowLong(hwnd, GWL_EXSTYLE, ex);
        }

        private bool IsRobRunOrMenuFocused()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;

                var sb = new StringBuilder(256);
                GetWindowText(fg, sb, sb.Capacity);
                string title = sb.ToString();

                return title.Contains("ROB RUN", StringComparison.OrdinalIgnoreCase)
                    || title.Contains("ROBRUN", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        // ---------- Settings hook ----------
        private void OnSettingsChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RedrawCrosshair();
                ApplySky();
            }));
        }

        // ---------- Crosshair ----------
        private void RedrawCrosshair()
        {
            CrosshairCanvas.Children.Clear();
            if (!Settings.CrosshairEnabled || !_isGameActive) return;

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
                DrawDot(cx, cy, Math.Max(2.0, thickness * 2.0), color);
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
                var ol = new Ellipse
                {
                    Width = diameter + 2.0,
                    Height = diameter + 2.0,
                    Fill = Brushes.Black,
                    Opacity = opacity
                };
                Canvas.SetLeft(ol, cx - r - 1.0);
                Canvas.SetTop(ol, cy - r - 1.0);
                CrosshairCanvas.Children.Add(ol);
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
                var ol = new Ellipse
                {
                    Width = outerSize + 2.0,
                    Height = outerSize + 2.0,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + 2.0,
                    Opacity = opacity
                };
                Canvas.SetLeft(ol, cx - outerSize / 2.0 - 1.0);
                Canvas.SetTop(ol, cy - outerSize / 2.0 - 1.0);
                CrosshairCanvas.Children.Add(ol);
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

        // ---------- Sky gradient ----------
        private void ApplySky()
        {
            if (!Settings.SkyEnabled || !_isGameActive)
            {
                SkyStopTop.Color = Colors.Transparent;
                SkyStopBottom.Color = Colors.Transparent;
                SetSkyHeight(0, true);
                return;
            }

            Color color = Settings.SkyColor;
            color.A = (byte)Math.Clamp(255.0 * Settings.SkyOpacity, 0, 255);

            SkyStopTop.Color = color;
            SkyStopBottom.Color = Color.FromArgb(0, color.R, color.G, color.B);

            if (!Settings.SkyAuto)
            {
                double target = RootGrid.ActualHeight * Settings.SkyHeightPercent;
                SetSkyHeight(target, true);
            }
        }

        private void SetSkyHeight(double height, bool animate)
        {
            if (animate)
            {
                var anim = new DoubleAnimation
                {
                    To = height,
                    Duration = TimeSpan.FromMilliseconds(250),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                };
                SkyRect.BeginAnimation(FrameworkElement.HeightProperty, anim);
            }
            else
            {
                SkyRect.BeginAnimation(FrameworkElement.HeightProperty, null);
                SkyRect.Height = height;
            }
        }

        private void SkyTimer_Tick(object sender, EventArgs e)
        {
            bool activeNow = IsRobRunOrMenuFocused();
            if (activeNow != _isGameActive)
            {
                _isGameActive = activeNow;
                RedrawCrosshair();
                ApplySky();
            }

            if (!_isGameActive || !Settings.SkyEnabled || !Settings.SkyAuto) return;

            try
            {
                int w = GetSystemMetrics(SM_CXSCREEN);
                int h = GetSystemMetrics(SM_CYSCREEN);
                if (w <= 0 || h <= 0) return;

                int cx = w / 2;
                Color c1 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.15));
                Color c2 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.50));
                Color c3 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.80));

                bool sky1 = IsSkyLike(c1);
                bool sky2 = IsSkyLike(c2);
                bool sky3 = IsSkyLike(c3);

                double heightPercent;
                if (sky3) heightPercent = 1.00;
                else if (sky2) heightPercent = 0.60;
                else if (sky1) heightPercent = 0.35;
                else heightPercent = 0.00;

                double target = RootGrid.ActualHeight * heightPercent;
                SetSkyHeight(target, true);
            }
            catch { /* ignore */ }
        }

        private static bool IsSkyLike(Color c)
        {
            int avg = (c.R + c.G + c.B) / 3;
            if (avg <= 110) return false;
            if (c.B < c.R - 10) return false;
            return true;
        }
    }
}
