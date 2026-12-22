using System;
using System.Runtime.InteropServices;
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
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] private static extern IntPtr GetWindowLongPtr32(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll", EntryPoint = "SetWindowLong")] private static extern IntPtr SetWindowLongPtr32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);
        private const int SM_CXSCREEN = 0, SM_CYSCREEN = 1;

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) => IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLongPtr32(hWnd, nIndex);
        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) => IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLongPtr32(hWnd, nIndex, dwNewLong);

        private readonly DispatcherTimer _skyTimer;
        private IntPtr _hwnd = IntPtr.Zero;

        public OverlayWindow()
        {
            InitializeComponent();
            Settings.Changed += OnSettingsChanged;
            Loaded += (_, __) => { ForceTopmost(); RedrawCrosshair(); ApplySky(); };
            SizeChanged += (_, __) => { RedrawCrosshair(); ApplySky(); };
            Closed += (_, __) => { Settings.Changed -= OnSettingsChanged; _skyTimer?.Stop(); };

            _skyTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(150) };
            _skyTimer.Tick += SkyTimer_Tick;
            _skyTimer.Start();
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

        private void ForceTopmost() { if (_hwnd != IntPtr.Zero) SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW); }
        private void OnSettingsChanged() => Dispatcher.BeginInvoke(new Action(() => { ForceTopmost(); RedrawCrosshair(); ApplySky(); }));

        private void RedrawCrosshair()
        {
            CrosshairCanvas.Children.Clear();
            if (!Settings.CrosshairEnabled || !GameDetector.IsGameActive()) return;
            double w = CrosshairCanvas.ActualWidth, h = CrosshairCanvas.ActualHeight;
            if (w <= 0 || h <= 0) return;
            double cx = w / 2.0, cy = h / 2.0;
            Color color = Settings.CrosshairColor;
            color.A = (byte)Math.Clamp(255.0 * Settings.CrosshairOpacity, 0, 255);
            int style = Settings.CrosshairStyle;
            if (style == 0) DrawDot(cx, cy, Settings.CrosshairSize, color);
            else if (style == 1) DrawCross(cx, cy, Settings.CrosshairSize, Settings.CrosshairThickness, Settings.CrosshairGap, color);
            else if (style == 2) { DrawCross(cx, cy, Settings.CrosshairSize, Settings.CrosshairThickness, Settings.CrosshairGap, color); DrawDot(cx, cy, Math.Max(2.0, Settings.CrosshairThickness * 2.0), color); }
            else if (style == 3) DrawCircle(cx, cy, Settings.CrosshairSize, Settings.CrosshairThickness, color);
        }

        private void DrawLine(Canvas canvas, double x1, double y1, double x2, double y2, double thickness, Color color)
        {
            double opacity = color.A / 255.0;
            if (Settings.CrosshairOutline)
                canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.Black, StrokeThickness = thickness + 2.0, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat, Opacity = opacity });
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = new SolidColorBrush(color), StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat });
        }

        private void DrawDot(double cx, double cy, double diameter, Color color)
        {
            double r = diameter / 2.0, opacity = color.A / 255.0;
            if (Settings.CrosshairOutline)
            {
                var ol = new Ellipse { Width = diameter + 2.0, Height = diameter + 2.0, Fill = Brushes.Black, Opacity = opacity };
                Canvas.SetLeft(ol, cx - r - 1.0); Canvas.SetTop(ol, cy - r - 1.0); CrosshairCanvas.Children.Add(ol);
            }
            var dot = new Ellipse { Width = diameter, Height = diameter, Fill = new SolidColorBrush(color) };
            Canvas.SetLeft(dot, cx - r); Canvas.SetTop(dot, cy - r); CrosshairCanvas.Children.Add(dot);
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
            double opacity = color.A / 255.0, outerSize = diameter + thickness;
            if (Settings.CrosshairOutline)
            {
                var ol = new Ellipse { Width = outerSize + 2.0, Height = outerSize + 2.0, Stroke = Brushes.Black, StrokeThickness = thickness + 2.0, Opacity = opacity };
                Canvas.SetLeft(ol, cx - outerSize / 2.0 - 1.0); Canvas.SetTop(ol, cy - outerSize / 2.0 - 1.0); CrosshairCanvas.Children.Add(ol);
            }
            var circle = new Ellipse { Width = outerSize, Height = outerSize, Stroke = new SolidColorBrush(color), StrokeThickness = thickness };
            Canvas.SetLeft(circle, cx - outerSize / 2.0); Canvas.SetTop(circle, cy - outerSize / 2.0); CrosshairCanvas.Children.Add(circle);
        }

        private void ApplySky()
        {
            if (!Settings.SkyEnabled || !GameDetector.IsGameActive())
            {
                SkyStopTop.Color = Colors.Transparent; SkyStopBottom.Color = Colors.Transparent; SetSkyHeight(0, true); return;
            }
            Color color = Settings.SkyColor; color.A = (byte)Math.Clamp(255.0 * Settings.SkyOpacity, 0, 255);
            SkyStopTop.Color = color; SkyStopBottom.Color = Color.FromArgb(0, color.R, color.G, color.B);
            if (!Settings.SkyAuto) { double target = RootGrid.ActualHeight * Settings.SkyHeightPercent; SetSkyHeight(target, true); }
        }

        private void SetSkyHeight(double height, bool animate)
        {
            if (animate)
            {
                var anim = new DoubleAnimation { To = height, Duration = TimeSpan.FromMilliseconds(250), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } };
                SkyRect.BeginAnimation(FrameworkElement.HeightProperty, anim);
            }
            else { SkyRect.BeginAnimation(FrameworkElement.HeightProperty, null); SkyRect.Height = height; }
        }

        private void SkyTimer_Tick(object sender, EventArgs e)
        {
            ForceTopmost();
            if (!Settings.SkyEnabled || !Settings.SkyAuto || !GameDetector.IsGameActive()) return;
            try
            {
                int w = GetSystemMetrics(SM_CXSCREEN), h = GetSystemMetrics(SM_CYSCREEN);
                if (w <= 0 || h <= 0) return;
                int cx = w / 2;
                Color c1 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.15));
                Color c2 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.50));
                Color c3 = ScreenSampler.GetPixelAt(cx, (int)(h * 0.80));
                double heightPercent = IsSkyLike(c3) ? 1.00 : IsSkyLike(c2) ? 0.60 : IsSkyLike(c1) ? 0.35 : 0.00;
                SetSkyHeight(RootGrid.ActualHeight * heightPercent, true);
            }
            catch { }
        }

        private static bool IsSkyLike(Color c)
        {
            int avg = (c.R + c.G + c.B) / 3;
            return avg > 110 && c.B >= c.R - 10;
        }
    }
}
