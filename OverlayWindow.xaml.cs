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
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        bool _skyKey, _skyHidden;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);

        const int W = 384, H = 216;
        readonly byte[] _frame = new byte[W * H * 4], _sky = new byte[W * H * 4];
        readonly bool[] _mask = new bool[W * H];
        readonly int[] _stack = new int[W * H];
        readonly WriteableBitmap _bmp = new WriteableBitmap(W, H, 96, 96, PixelFormats.Pbgra32, null);
        readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        bool _active;

        public OverlayWindow()
        {
            InitializeComponent();
            Left = 0; Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
            SkyImage.Source = _bmp;
            AudioDucker.InitWavs();

            Settings.Changed += Redraw;
            SizeChanged += (s, e) => Redraw();
            _timer.Tick += (s, e) =>
            {
                bool now = GameDetector.IsGameActive();
                if (now != _active) { _active = now; Redraw(); }
                if (Settings.FpsBoostEnabled) FpsBooster.Refresh();
                bool key = GetAsyncKeyState(0x77) < 0; // F8: быстро убрать или вернуть небо
                if (key && !_skyKey) _skyHidden = !_skyHidden;
                _skyKey = key;
                UpdateSky();
            };
            _timer.Start();
            Closed += (s, e) => { _timer.Stop(); Settings.Changed -= Redraw; AudioDucker.Shutdown(); };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr h = new WindowInteropHelper(this).Handle;
            // клики проходят насквозь, окно не берёт фокус
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
            // оверлей не попадает в свой же захват экрана
            SetWindowDisplayAffinity(h, 0x11);
        }

        void UpdateSky()
        {
            if (!_active || !Settings.SkyEnabled || _skyHidden || !ScreenSampler.Capture(W, H, _frame))
            {
                SkyImage.Visibility = Visibility.Collapsed;
                return;
            }
            SkyImage.Visibility = Visibility.Visible;
            BuildMask();
            CloseGaps();
            Paint();
            _bmp.WritePixels(new Int32Rect(0, 0, W, H), _sky, W * 4, 0);
        }

        // Заливка от верха экрана: растём по плавному градиенту, на краях гор и зданий стоп
        void BuildMask()
        {
            Array.Clear(_mask, 0, _mask.Length);
            int maxY = (int)(H * (Settings.SkyAuto ? 0.75 : Settings.SkyHeightPercent));
            int n = 0;

            // В помещении вверху нет цветов неба: тогда не рисуем вообще
            int sky = 0, total = 0;
            for (int y = (int)(H * 0.08); y < (int)(H * 0.18); y++)
                for (int x = 0; x < W; x++) { total++; if (IsSky((y * W + x) * 4)) sky++; }
            if (sky < total * 0.6) return;
            for (int y = (int)(H * 0.08); y < (int)(H * 0.18) && y < maxY; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, p = i * 4;
                    if (IsSky(p)) { _mask[i] = true; _stack[n++] = i; }
                }

            while (n > 0)
            {
                int i = _stack[--n], x = i % W, y = i / W;
                if (x > 0) Grow(i, i - 1, ref n);
                if (x < W - 1) Grow(i, i + 1, ref n);
                if (y > 0) Grow(i, i - W, ref n);
                if (y < maxY - 1) Grow(i, i + W, ref n);
            }
        }

        // голубое небо, светлая дымка у горизонта или закат (песок и дерево не проходят)
        bool IsSky(int p)
        {
            int b = _frame[p], g = _frame[p + 1], r = _frame[p + 2];
            bool blue = b >= 150 && b > r + 15;
            bool haze = r + g + b > 600 && b >= r - 8;
            bool sunset = r >= 195 && r > g + 30 && b >= 70 && b >= g - 45;
            bool pink = r >= 190 && b >= 130 && b >= g - 5;
            return blue || haze || sunset || pink;
        }

        void Grow(int from, int to, ref int n)
        {
            if (_mask[to]) return;
            int a = from * 4, b = to * 4;
            int diff = Math.Abs(_frame[a] - _frame[b]) + Math.Abs(_frame[a + 1] - _frame[b + 1]) + Math.Abs(_frame[a + 2] - _frame[b + 2]);
            if (diff > 22 || !IsSky(b)) return;
            _mask[to] = true;
            _stack[n++] = to;
        }

        // Убираем тонкие полоски: дырка до 3 пикселей между двумя кусками неба тоже небо
        void CloseGaps()
        {
            for (int x = 0; x < W; x++)
            {
                int last = -1;
                for (int y = 0; y < H; y++)
                {
                    if (!_mask[y * W + x]) continue;
                    if (last >= 0 && y - last > 1 && y - last <= 4)
                        for (int k = last + 1; k < y; k++) _mask[k * W + x] = true;
                    last = y;
                }
            }
        }

        byte[] _art;      // готовая картина неба
        string _artKey;

        void Paint()
        {
            string key = Settings.SkyPreset + Settings.SkyColor.ToString();
            if (key != _artKey) { _artKey = key; _art = CloudSky.Render(W, H); }

            double opacity = Math.Clamp(Settings.SkyOpacity, 0, 0.97);
            int drift = (int)(Environment.TickCount64 / 400 % W); // облака медленно плывут
            int top = (int)(H * 0.08);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, p = i * 4, q = (y * W + (x + drift) % W) * 4;
                    bool on = _mask[i] || (y < top && _mask[(top + 2) * W + x]);
                    double a = on ? opacity : 0;
                    _sky[p] = (byte)(_art[q] * a);
                    _sky[p + 1] = (byte)(_art[q + 1] * a);
                    _sky[p + 2] = (byte)(_art[q + 2] * a);
                    _sky[p + 3] = (byte)(255 * a);
                }
        }

        void Redraw()
        {
            CrosshairCanvas.Children.Clear();
            if (!Settings.CrosshairEnabled || !_active) return;

            double cx = ActualWidth / 2, cy = ActualHeight / 2;
            double s = Settings.CrosshairSize, t = Settings.CrosshairThickness, g = Settings.CrosshairGap;
            int style = Settings.CrosshairStyle;

            if (style == 1 || style == 2)
            {
                Box(cx - t / 2, cy - g - s, t, s);
                Box(cx - t / 2, cy + g, t, s);
                Box(cx - g - s, cy - t / 2, s, t);
                Box(cx + g, cy - t / 2, s, t);
            }
            if (style == 0) Round(cx, cy, s, true);
            if (style == 2) Round(cx, cy, Math.Max(2, t * 2), true);
            if (style == 3) Round(cx, cy, s + t, false);
        }

        void Box(double x, double y, double w, double h) =>
            Add(new Rectangle { Fill = new SolidColorBrush(Settings.CrosshairColor) }, x, y, w, h);

        void Round(double cx, double cy, double d, bool filled)
        {
            var e = new Ellipse();
            var brush = new SolidColorBrush(Settings.CrosshairColor);
            if (filled) e.Fill = brush;
            else { e.Stroke = brush; e.StrokeThickness = Settings.CrosshairThickness; }
            Add(e, cx - d / 2, cy - d / 2, d, d);
        }

        void Add(Shape shape, double x, double y, double w, double h)
        {
            shape.Width = w; shape.Height = h;
            shape.Opacity = Settings.CrosshairOpacity;
            if (Settings.CrosshairOutline)
                shape.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, ShadowDepth = 0, BlurRadius = 3, Opacity = 1 };
            Canvas.SetLeft(shape, x); Canvas.SetTop(shape, y);
            CrosshairCanvas.Children.Add(shape);
        }
    }
}
