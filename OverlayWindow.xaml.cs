using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    public partial class OverlayWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private readonly ScreenSampler _sampler = new ScreenSampler();
        private readonly CloudSky _sky = new CloudSky();
        private readonly FpsBooster _booster = new FpsBooster();
        private readonly GameDetector _detector = new GameDetector();

        private WriteableBitmap? _bitmap;
        private byte[]? _frameBuffer;
        private byte[]? _maskBuffer;

        private readonly int _renderScaleDiv = 3; // 1/3 экрана для экономии CPU
        private int _bufW;
        private int _bufH;

        public AppSettings Settings { get; set; } = new AppSettings();

        public OverlayWindow()
        {
            InitializeComponent();
            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += (_, _) => Cleanup();
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            ex |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            SetWindowLong(hwnd, GWL_EXSTYLE, ex);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Left = SystemParameters.PrimaryScreenLeft;
            Top = SystemParameters.PrimaryScreenTop;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;

            _bufW = Math.Max(64, (int)(Width / _renderScaleDiv));
            _bufH = Math.Max(64, (int)(Height / _renderScaleDiv));

            _bitmap = new WriteableBitmap(_bufW, _bufH, 96, 96, PixelFormats.Pbgra32, null);
            _frameBuffer = new byte[_bufW * _bufH * 4];
            _maskBuffer = new byte[_bufW * _bufH];
            OverlayImage.Source = _bitmap;

            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            if (_bitmap == null || _frameBuffer == null || _maskBuffer == null) return;

            // Рендерим только когда ROB RUN в фокусе
            if (!_detector.IsGameForeground())
                return;

            if (!_booster.CanRender(Settings.OverlayFps))
                return;

            if (!Settings.EnableCustomSky && !Settings.EnableGammaControl)
                return;

            // 1. Захват уменьшенной копии экрана
            _sampler.Capture(_bufW, _bufH, Settings.SkyMaxScreenRatio);

            // 2. Маска неба (связность сверху вниз + отсечение дома/HUD)
            _sampler.BuildSkyMask(_maskBuffer);

            // 3. Рендер неба в Pbgra32 с учётом маски
            _sky.Render(
                _frameBuffer,
                _maskBuffer,
                _bufW,
                _bufH,
                (float)_booster.ElapsedSeconds,
                Settings,
                _sampler.AverageSkyColor);

            // 4. Обновление WPF-битмапа
            _bitmap.WritePixels(new Int32Rect(0, 0, _bufW, _bufH), _frameBuffer, _bufW * 4, 0);

            // 5. Гамма (только мягкое затемнение/холодный сдвиг)
            if (Settings.EnableGammaControl)
                GammaRamp.ApplySoftNight(Settings.GammaBrightness, Settings.BlueShift);
            else
                GammaRamp.Restore();
        }

        private void Cleanup()
        {
            CompositionTarget.Rendering -= OnRendering;
            GammaRamp.Restore();
            _sampler.Dispose();
        }
    }
}
