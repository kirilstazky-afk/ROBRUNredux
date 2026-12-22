using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ROBRUNRedux
{
    public partial class OverlayWindow : Window
    {
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

        private readonly ScreenSampler _sampler = new ScreenSampler();
        private readonly CloudSky _sky = new CloudSky();
        private readonly FpsBooster _booster = new FpsBooster();
        private readonly GameDetector _detector = new GameDetector();
        private readonly FullscreenHelper _fullscreen = new FullscreenHelper();
        private AudioDucker _audioDucker;
        private AudioShotDetector _shotDetector;
        private CustomBulletTracers _tracers;
        private CrosshairRenderer _crosshair;

        private WriteableBitmap _bitmap;
        private byte[] _frameBuffer, _maskBuffer;
        private int _bufW, _bufH, _lastScaleDiv = -1;
        private IntPtr _hwnd;
        private DateTime _lastTopmost = DateTime.MinValue;
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private double _lastFrameMs, _lastBrightness, _lastBlue;
        private bool _wasInsert, _wasEnd, _gammaApplied;

        public AppSettings Settings { get; set; } = new AppSettings();
        public int CurrentOverlayFps => _booster.CurrentOverlayFps;
        public Action OnRequestMenu { get; set; }

        public OverlayWindow()
        {
            InitializeComponent();
            SourceInitialized += OnSourceReady;
            Loaded += (_, _) => OnLoaded();
            Closed += (_, _) => Cleanup();
        }

        private void OnSourceReady(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            // прозрачное для мыши, без фокуса, скрыто из Alt+Tab
            SetWindowLong(_hwnd, -20, GetWindowLong(_hwnd, -20) | 0x20 | 0x80000 | 0x08000000 | 0x80);
            SetWindowDisplayAffinity(_hwnd, 0x11);
        }

        private void OnLoaded()
        {
            RecreateBuffer();
            _crosshair = new CrosshairRenderer(CrosshairCanvas, _detector);
            try
            {
                _shotDetector = new AudioShotDetector();
                _shotDetector.Start();
                _tracers = new CustomBulletTracers(TracerCanvas, _detector, _shotDetector);
            }
            catch (Exception ex) { MessageBox.Show("Трекеры не запустились: " + ex.Message); }

            _fullscreen.EnableFullscreenOptimizationsForGame();
            UpdateAudioDucker();
            CompositionTarget.Rendering += OnRendering;
        }

        public void RecreateBuffer()
        {
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;

            _lastScaleDiv = Math.Clamp(Settings.RenderScaleDiv, 1, 4);
            _bufW = Math.Max(64, (int)(Width / (_lastScaleDiv * 4)));
            _bufH = Math.Max(64, (int)(Height / (_lastScaleDiv * 4)));
            _bitmap = new WriteableBitmap(_bufW, _bufH, 96, 96, PixelFormats.Pbgra32, null);
            _frameBuffer = new byte[_bufW * _bufH * 4];
            _maskBuffer = new byte[_bufW * _bufH];
            OverlayImage.Source = _bitmap;
        }

        public void UpdateAudioDucker()
        {
            if (Settings.DuckExternalAudio)
            {
                _audioDucker ??= new AudioDucker();
                _audioDucker.SetExternalAppsVolume((float)(Settings.ExternalVolume / 100.0));
            }
            else _audioDucker?.SetExternalAppsVolume(1.0f);
        }

        private static void ToggleMenu()
        {
            Window menu = Application.Current.MainWindow;
            if (menu == null) return;
            if (menu.WindowState == WindowState.Minimized)
            {
                menu.WindowState = WindowState.Normal;
                menu.Topmost = true;
                menu.Activate();
            }
            else
            {
                menu.Topmost = false;
                menu.WindowState = WindowState.Minimized;
            }
        }

        private bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

        private void OnRendering(object sender, EventArgs e)
        {
            double now = _sw.Elapsed.TotalMilliseconds;
            double dt = Math.Clamp((now - _lastFrameMs) / 1000.0, 0, 0.1);
            _lastFrameMs = now;

            bool insert = Down(0x2D), end = Down(0x23);
            if (insert && !_wasInsert) ToggleMenu();
            if (end && !_wasEnd && _detector.BindForeground())
                System.Media.SystemSounds.Asterisk.Play();
            _wasInsert = insert;
            _wasEnd = end;

            if (_lastScaleDiv != Math.Clamp(Settings.RenderScaleDiv, 1, 4)) RecreateBuffer();

            _crosshair?.Update(dt);

            if (!_detector.IsGameForeground())
            {
                OverlayImage.Visibility = TracerCanvas.Visibility = NightTint.Visibility = Visibility.Collapsed;
                RestoreGamma();
                return;
            }
            OverlayImage.Visibility = TracerCanvas.Visibility = Visibility.Visible;

            if ((DateTime.UtcNow - _lastTopmost).TotalMilliseconds > 500)
            {
                _lastTopmost = DateTime.UtcNow;
                if (Settings.ForceBorderless)
                    _fullscreen.EnsureBorderlessFullscreen(_detector.GetGameWindowHandle());
                SetWindowPos(_hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            }

            _tracers?.Update(now);

            if (_booster.CanRender(Settings.OverlayFps))
            {
                Array.Clear(_frameBuffer, 0, _frameBuffer.Length);
                if (Settings.EnableNightSky || Settings.EnableNightMask)
                {
                    _sampler.Capture(_bufW, _bufH);
                    _sampler.BuildSkyMask(_maskBuffer);
                }
                if (Settings.EnableNightSky)
                    _sky.Render(_frameBuffer, _maskBuffer, _bufW, _bufH,
                        _booster.ElapsedSeconds, Settings, _sampler.AverageSkyColor);
                _bitmap.WritePixels(new Int32Rect(0, 0, _bufW, _bufH), _frameBuffer, _bufW * 4, 0);
                _booster.MarkFrame(now);
            }

            UpdateTint();
            UpdateGamma();
        }

        private void UpdateTint()
        {
            byte alpha = (byte)Math.Clamp((int)(Settings.NightMaskStrength * 1.1), 0, 68);
            if (!Settings.EnableNightMask || _sampler.IsInterior || alpha == 0)
            {
                NightTint.Visibility = Visibility.Collapsed;
                return;
            }

            Color c = Settings.SkyPreset == 1 ? Color.FromArgb(alpha, 28, 6, 4)
                    : Settings.SkyPreset == 2 ? Color.FromArgb(alpha, 14, 6, 36)
                    : Color.FromArgb(alpha, 6, 14, 36);
            if (NightTint.Fill is not SolidColorBrush old || old.Color != c)
                NightTint.Fill = new SolidColorBrush(c);
            NightTint.Visibility = Visibility.Visible;
        }

        private void UpdateGamma()
        {
            if (!Settings.EnableGammaControl)
            {
                RestoreGamma();
                return;
            }
            if (_gammaApplied && Settings.GammaBrightness == _lastBrightness && Settings.BlueShift == _lastBlue) return;

            GammaRamp.ApplySoftNight(Settings.GammaBrightness, Settings.BlueShift);
            _gammaApplied = true;
            _lastBrightness = Settings.GammaBrightness;
            _lastBlue = Settings.BlueShift;
        }

        private void RestoreGamma()
        {
            if (!_gammaApplied) return;
            GammaRamp.Restore();
            _gammaApplied = false;
        }

        private void Cleanup()
        {
            CompositionTarget.Rendering -= OnRendering;
            GammaRamp.Restore();
            _tracers?.Dispose();
            _crosshair?.Dispose();
            _shotDetector?.Dispose();
            _audioDucker?.Dispose();
            _sampler.Dispose();
        }
    }
}
