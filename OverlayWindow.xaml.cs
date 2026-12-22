using System;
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

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
            IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLongPtr32(hWnd, nIndex);

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
            IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLongPtr32(hWnd, nIndex, dwNewLong);

        private const int GW = 96;
        private const int GH = 54;

        private readonly DispatcherTimer _skyTimer;
        private IntPtr _hwnd = IntPtr.Zero;

        private readonly byte[] _frameRgb = new byte[GW * GH * 3];
        private readonly byte[] _skyPixels = new byte[GW * GH * 4];
        private readonly float[] _mask = new float[GW * GH];
        private readonly float[] _maskTmp = new float[GW * GH];
        private readonly float[] _edge = new float[GW * GH];

        private WriteableBitmap _skyBitmap;

        private bool _lastGameActive;
        private long _lastHash;
        private long _lastRefreshTicks;

        public OverlayWindow()
        {
            InitializeComponent();

            AudioDucker.InitWavs();

            _skyBitmap = new WriteableBitmap(GW, GH, 96, 96, PixelFormats.Pbgra32, null);
            SkyImage.Source = _skyBitmap;

            Settings.Changed += OnSettingsChanged;

            Loaded += (_, __) =>
            {
                ForceTopmost();
                _lastGameActive = GameDetector.IsGameActive();
                RedrawCrosshair();
                UpdateSky();
            };

            SizeChanged += (_, __) =>
            {
                RedrawCrosshair();
                UpdateSky();
            };

            Closed += (_, __) =>
            {
                Settings.Changed -= OnSettingsChanged;
                _skyTimer?.Stop();
                AudioDucker.Shutdown();
            };

            _skyTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(33)
            };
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
                _lastHash = 0;
                UpdateSky();
            }));
        }

        // ================= CROSSHAIR =================
        private void RedrawCrosshair()
        {
            CrosshairCanvas.Children.Clear();
            if (!Settings.CrosshairEnabled || !GameDetector.IsGameActive()) return;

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

            if (style == 0) DrawDot(cx, cy, size, color);
            else if (style == 1) DrawCross(cx, cy, size, thickness, gap, color);
            else if (style == 2)
            {
                DrawCross(cx, cy, size, thickness, gap, color);
                DrawDot(cx, cy, Math.Max(2.0, thickness * 2.0), color);
            }
            else if (style == 3) DrawCircle(cx, cy, size, thickness, color);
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

        // ================= SKY =================
        private void SkyTimer_Tick(object sender, EventArgs e)
        {
            ForceTopmost();
            AudioDucker.UpdateMuteState();

            if (Settings.FpsBoostEnabled &&
                (Environment.TickCount64 - _lastRefreshTicks) > 1000)
            {
                _lastRefreshTicks = Environment.TickCount64;
                FpsBooster.Refresh();
            }

            bool active = GameDetector.IsGameActive();
            if (active != _lastGameActive)
            {
                _lastGameActive = active;
                RedrawCrosshair();
                _lastHash = 0;
                UpdateSky();
            }

            if (!active || !Settings.SkyEnabled)
            {
                if (SkyImage.Visibility != Visibility.Collapsed)
                    SkyImage.Visibility = Visibility.Collapsed;
                return;
            }

            if (SkyImage.Visibility != Visibility.Visible)
                SkyImage.Visibility = Visibility.Visible;

            UpdateSky();
        }

        private void UpdateSky()
        {
            if (!Settings.SkyEnabled || !GameDetector.IsGameActive())
            {
                Array.Clear(_skyPixels, 0, _skyPixels.Length);
                _skyBitmap.WritePixels(new Int32Rect(0, 0, GW, GH), _skyPixels, GW * 4, 0);
                return;
            }

            if (!ScreenSampler.CaptureDownscaled(GW, GH, _frameRgb))
                return;

            long hash = 17;
            for (int i = 0; i < _frameRgb.Length; i += 113)
                hash = unchecked(hash * 31 + _frameRgb[i]);

            if (hash == _lastHash)
                return;

            _lastHash = hash;

            BuildSkyMask();
            BlurMask();
            RenderSkyPixels();

            _skyBitmap.WritePixels(new Int32Rect(0, 0, GW, GH), _skyPixels, GW * 4, 0);
        }

        private bool IsHudZone(int x, int y)
        {
            if (x < GW * 0.24 && y < GH * 0.26) return true;
            if (x > GW * 0.72 && y < GH * 0.14) return true;
            if (y > GH * 0.85) return true;
            return false;
        }

        private void BuildSkyMask()
        {
            Array.Clear(_mask, 0, _mask.Length);
            Array.Clear(_edge, 0, _edge.Length);

            // 1. Edge map по яркости (для поиска гор/зданий/песка)
            for (int y = 1; y < GH - 1; y++)
            {
                for (int x = 1; x < GW - 1; x++)
                {
                    int i = (y * GW + x) * 3;
                    int iL = (y * GW + x - 1) * 3;
                    int iR = (y * GW + x + 1) * 3;
                    int iU = ((y - 1) * GW + x) * 3;
                    int iD = ((y + 1) * GW + x) * 3;

                    float lum = 0.299f * _frameRgb[i] + 0.587f * _frameRgb[i + 1] + 0.114f * _frameRgb[i + 2];
                    float lumL = 0.299f * _frameRgb[iL] + 0.587f * _frameRgb[iL + 1] + 0.114f * _frameRgb[iL + 2];
                    float lumR = 0.299f * _frameRgb[iR] + 0.587f * _frameRgb[iR + 1] + 0.114f * _frameRgb[iR + 2];
                    float lumU = 0.299f * _frameRgb[iU] + 0.587f * _frameRgb[iU + 1] + 0.114f * _frameRgb[iU + 2];
                    float lumD = 0.299f * _frameRgb[iD] + 0.587f * _frameRgb[iD + 1] + 0.114f * _frameRgb[iD + 2];

                    _edge[y * GW + x] = Math.Abs(lum - lumL) + Math.Abs(lum - lumR) + Math.Abs(lum - lumU) + Math.Abs(lum - lumD);
                }
            }

            // 2. Жёсткий предел высоты — 65% экрана в авто-режиме
            int maxY;
            if (Settings.SkyAuto)
            {
                maxY = (int)(GH * 0.65);
            }
            else
            {
                double h = Math.Clamp(Settings.SkyHeightPercent, 0.10, 0.95);
                maxY = Math.Max(4, (int)(GH * h));
            }

            // 3. По колонкам: сравнение с верхом + поиск горизонта по краям
            for (int x = 0; x < GW; x++)
            {
                float topR = 0, topG = 0, topB = 0;
                int samples = 0;
                for (int y = 1; y <= 3 && y < GH; y++)
                {
                    if (IsHudZone(x, y)) continue;
                    int i = (y * GW + x) * 3;
                    topR += _frameRgb[i];
                    topG += _frameRgb[i + 1];
                    topB += _frameRgb[i + 2];
                    samples++;
                }
                if (samples == 0) continue;
                topR /= samples; topG /= samples; topB /= samples;

                float topLum = 0.299f * topR + 0.587f * topG + 0.114f * topB;
                if (topLum < 30f) continue;

                int lastSkyY = -1;
                bool firstBlockOk = true;

                for (int y = 0; y < GH && y < maxY; y++)
                {
                    if (IsHudZone(x, y)) continue;

                    int i = (y * GW + x) * 3;
                    float r = _frameRgb[i];
                    float g = _frameRgb[i + 1];
                    float b = _frameRgb[i + 2];

                    float edge = _edge[y * GW + x];

                    float dev = Math.Abs(r - topR) + Math.Abs(g - topG) + Math.Abs(b - topB);
                    float tolerance = 42f + y * 2.2f;

                    float smoothness = (float)Math.Exp(-edge / 28f);
                    float likelihood = smoothness * (float)Math.Exp(-dev / (tolerance * 0.65f));

                    if (y <= 2 && firstBlockOk)
                    {
                        _mask[y * GW + x] = Math.Max(likelihood, 0.85f);
                        lastSkyY = y;
                        continue;
                    }

                    if (likelihood > 0.52f)
                    {
                        _mask[y * GW + x] = likelihood;
                        lastSkyY = y;
                    }
                    else
                    {
                        bool resumes = false;
                        if (y + 3 < GH && y + 3 < maxY)
                        {
                            int i2 = ((y + 2) * GW + x) * 3;
                            int i3 = ((y + 3) * GW + x) * 3;
                            float e2 = _edge[(y + 2) * GW + x];
                            float e3 = _edge[(y + 3) * GW + x];

                            float d2 = Math.Abs(_frameRgb[i2] - topR) + Math.Abs(_frameRgb[i2 + 1] - topG) + Math.Abs(_frameRgb[i2 + 2] - topB);
                            float d3 = Math.Abs(_frameRgb[i3] - topR) + Math.Abs(_frameRgb[i3 + 1] - topG) + Math.Abs(_frameRgb[i3 + 2] - topB);

                            if (d2 < tolerance && d3 < tolerance && e2 < 40f && e3 < 40f)
                                resumes = true;
                        }

                        if (!resumes)
                        {
                            if (y < 4) firstBlockOk = false;
                            break;
                        }
                    }
                }

                // Заполняем мелкие пропуски внутри найденного диапазона
                if (lastSkyY > 2)
                {
                    for (int y = 0; y <= lastSkyY && y < maxY; y++)
                    {
                        if (IsHudZone(x, y)) continue;
                        if (_mask[y * GW + x] < 0.3f)
                        {
                            int i = (y * GW + x) * 3;
                            float d = Math.Abs(_frameRgb[i] - topR) + Math.Abs(_frameRgb[i + 1] - topG) + Math.Abs(_frameRgb[i + 2] - topB);
                            float tol = 80f + y * 3f;
                            if (d < tol) _mask[y * GW + x] = 0.65f;
                        }
                    }
                }

                if (!Settings.SkyAuto)
                {
                    int fadeStart = (int)(maxY * 0.65);
                    for (int y = fadeStart; y < GH; y++)
                    {
                        float t = 1f - (float)(y - fadeStart) / Math.Max(1, maxY - fadeStart);
                        t = Math.Clamp(t, 0f, 1f);
                        _mask[y * GW + x] *= t;
                    }
                }
            }
        }

        private void BlurMask()
        {
            Array.Copy(_mask, _maskTmp, _mask.Length);

            for (int y = 0; y < GH; y++)
            {
                for (int x = 0; x < GW; x++)
                {
                    float sum = 0f;
                    float wsum = 0f;

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= GH) continue;

                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= GW) continue;

                            float w = (dx == 0 && dy == 0) ? 4f : (dx == 0 || dy == 0) ? 2f : 1f;
                            sum += _maskTmp[yy * GW + xx] * w;
                            wsum += w;
                        }
                    }

                    _mask[y * GW + x] = sum / wsum;
                }
            }

            Array.Copy(_mask, _maskTmp, _mask.Length);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x);
            int yi = (int)Math.Floor(y);
            float xf = x - xi;
            float yf = y - yi;

            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);

            float a = Hash(xi, yi, seed);
            float b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed);
            float d = Hash(xi + 1, yi + 1, seed);

            return (a * (1f - u) + b * u) * (1f - v) + (c * (1f - u) + d * u) * v;
        }

        private static float Fbm(float x, float y, int seed)
        {
            float val = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int i = 0; i < 3; i++)
            {
                val += amp * Noise(x * freq, y * freq, seed + i * 17);
                amp *= 0.5f;
                freq *= 2.0f;
            }
            return val;
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        private static Color Scale(Color c, float f)
        {
            return Color.FromRgb(
                (byte)Math.Clamp(c.R * f, 0, 255),
                (byte)Math.Clamp(c.G * f, 0, 255),
                (byte)Math.Clamp(c.B * f, 0, 255));
        }

        private void RenderSkyPixels()
        {
            Color top, bottom, cloud;
            float cloudThreshold;
            float opacity;
            int seed;

            switch (Settings.SkyPreset)
            {
                case 0:
                    top = Color.FromRgb(45, 130, 200);
                    bottom = Color.FromRgb(175, 220, 245);
                    cloud = Color.FromRgb(255, 255, 255);
                    cloudThreshold = 0.52f;
                    opacity = 0.60f;
                    seed = 11;
                    break;

                case 1:
                    top = Color.FromRgb(8, 12, 35);
                    bottom = Color.FromRgb(55, 25, 95);
                    cloud = Color.FromRgb(110, 65, 170);
                    cloudThreshold = 0.45f;
                    opacity = 0.85f;
                    seed = 23;
                    break;

                case 2:
                    top = Color.FromRgb(205, 55, 80);
                    bottom = Color.FromRgb(255, 175, 120);
                    cloud = Color.FromRgb(255, 215, 175);
                    cloudThreshold = 0.48f;
                    opacity = 0.78f;
                    seed = 37;
                    break;

                case 3:
                    top = Color.FromRgb(45, 0, 5);
                    bottom = Color.FromRgb(160, 15, 25);
                    cloud = Color.FromRgb(230, 60, 60);
                    cloudThreshold = 0.45f;
                    opacity = 0.82f;
                    seed = 51;
                    break;

                default:
                    Color baseCol = Settings.SkyColor;
                    top = Scale(baseCol, 0.65f);
                    bottom = Lerp(baseCol, Colors.White, 0.35f);
                    cloud = Lerp(baseCol, Colors.White, 0.55f);
                    cloudThreshold = 0.50f;
                    opacity = (float)Math.Clamp(Settings.SkyOpacity, 0.15, 0.90);
                    seed = 7;
                    break;
            }

            opacity *= (float)Math.Clamp(Settings.SkyOpacity / 0.65, 0.35, 1.15);
            opacity = Math.Clamp(opacity, 0.12f, 0.92f);

            float drift = (Environment.TickCount64 % 100000) * 0.00004f;

            for (int y = 0; y < GH; y++)
            {
                float v = y / (float)(GH - 1);
                for (int x = 0; x < GW; x++)
                {
                    int mIdx = y * GW + x;
                    float m = _mask[mIdx];
                    int pIdx = mIdx * 4;

                    if (m <= 0.02f)
                    {
                        _skyPixels[pIdx + 0] = 0;
                        _skyPixels[pIdx + 1] = 0;
                        _skyPixels[pIdx + 2] = 0;
                        _skyPixels[pIdx + 3] = 0;
                        continue;
                    }

                    float n = Fbm(x * 0.09f, y * 0.13f + drift, seed);
                    float cf = Math.Clamp((n - cloudThreshold) / 0.25f, 0f, 1f);
                    cf = cf * cf * (3f - 2f * cf);

                    Color c = Lerp(top, bottom, v);
                    c = Lerp(c, cloud, cf * 0.72f);

                    float a = m * opacity * (0.82f + 0.18f * cf);
                    int A = (int)Math.Clamp(a * 255f, 0, 255);

                    _skyPixels[pIdx + 0] = (byte)(c.B * A / 255);
                    _skyPixels[pIdx + 1] = (byte)(c.G * A / 255);
                    _skyPixels[pIdx + 2] = (byte)(c.R * A / 255);
                    _skyPixels[pIdx + 3] = (byte)A;
                }
            }
        }
    }
}
