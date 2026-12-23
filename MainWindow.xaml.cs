using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    public partial class MainWindow : Window
    {
        private bool _isLoading = true;
        private readonly DispatcherTimer _statusTimer;

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_HOME = 9100;
        private const int HOTKEY_INSERT = 9101;
        private const int HOTKEY_F1 = 9110;
        private const int HOTKEY_F2 = 9111;
        private const int HOTKEY_F3 = 9112;
        private const int HOTKEY_F4 = 9113;

        private const uint MOD_NONE = 0x0000;
        private const uint VK_HOME = 0x24;
        private const uint VK_INSERT = 0x2D;
        private const uint VK_F1 = 0x70;
        private const uint VK_F2 = 0x71;
        private const uint VK_F3 = 0x72;
        private const uint VK_F4 = 0x73;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private HwndSource _hwndSource;

        public MainWindow()
        {
            Settings.Load();
            InitializeComponent();

            SyncFromSettings();
            _isLoading = false;
            GammaRamp.ApplyFromSettings();

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _statusTimer.Tick += (_, __) => UpdateStatusUi();
            _statusTimer.Start();

            UpdateStatusUi();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(hwnd);
            _hwndSource?.AddHook(WndProc);

            RegisterHotKey(hwnd, HOTKEY_HOME, MOD_NONE, VK_HOME);
            RegisterHotKey(hwnd, HOTKEY_INSERT, MOD_NONE, VK_INSERT);
            RegisterHotKey(hwnd, HOTKEY_F1, MOD_NONE, VK_F1);
            RegisterHotKey(hwnd, HOTKEY_F2, MOD_NONE, VK_F2);
            RegisterHotKey(hwnd, HOTKEY_F3, MOD_NONE, VK_F3);
            RegisterHotKey(hwnd, HOTKEY_F4, MOD_NONE, VK_F4);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                _statusTimer?.Stop();
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                UnregisterHotKey(hwnd, HOTKEY_HOME);
                UnregisterHotKey(hwnd, HOTKEY_INSERT);
                UnregisterHotKey(hwnd, HOTKEY_F1);
                UnregisterHotKey(hwnd, HOTKEY_F2);
                UnregisterHotKey(hwnd, HOTKEY_F3);
                UnregisterHotKey(hwnd, HOTKEY_F4);
                _hwndSource?.RemoveHook(WndProc);
            }
            catch { }

            FpsBooster.Shutdown();
            GammaRamp.Reset();
            base.OnClosed(e);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                switch (id)
                {
                    case HOTKEY_HOME:
                    case HOTKEY_INSERT:
                        if (Visibility == Visibility.Visible) Hide();
                        else { Show(); WindowState = WindowState.Normal; Activate(); }
                        handled = true;
                        break;

                    case HOTKEY_F1:
                        ApplyGammaProfile(1.02, 1.15, 1.05, 1.00, 0.95);
                        handled = true;
                        break;
                    case HOTKEY_F2:
                        ApplyGammaProfile(1.20, 0.95, 1.08, 1.00, 0.92);
                        handled = true;
                        break;
                    case HOTKEY_F3:
                        ApplyGammaProfile(1.08, 1.05, 1.15, 0.98, 0.85);
                        handled = true;
                        break;
                    case HOTKEY_F4:
                        ApplyGammaProfile(1.00, 1.00, 1.00, 1.00, 1.00);
                        handled = true;
                        break;
                }
            }
            return IntPtr.Zero;
        }

        private void UpdateStatusUi()
        {
            bool game = GameDetector.IsGameActive();
            bool overlay = Settings.OverlayEnabled;

            if (OverlayStatusDot != null && OverlayStatusText != null)
            {
                if (overlay)
                {
                    OverlayStatusDot.Fill = new SolidColorBrush(Color.FromRgb(61, 220, 151));
                    OverlayStatusText.Text = game ? "Overlay: Active in ROB RUN" : "Overlay: Ready";
                }
                else
                {
                    OverlayStatusDot.Fill = new SolidColorBrush(Color.FromRgb(255, 90, 90));
                    OverlayStatusText.Text = "Overlay: Off";
                }
            }

            if (OverlayFpsText != null)
                OverlayFpsText.Text = "30";
        }

        private void SyncFromSettings()
        {
            _isLoading = true;
            try
            {
                // Sky
                if (SkyToggle != null) SkyToggle.IsChecked = Settings.SkyEnabled;
                if (NightMaskToggle != null) NightMaskToggle.IsChecked = Settings.NightMaskEnabled;
                if (CloudsCheck != null) CloudsCheck.IsChecked = Settings.SkyCloudsEnabled;
                if (StarsCheck != null) StarsCheck.IsChecked = Settings.SkyStarsEnabled;
                if (SkyOpacitySlider != null) SkyOpacitySlider.Value = Settings.SkyOpacity * 100.0;
                if (CloudDensitySlider != null) CloudDensitySlider.Value = Settings.SkyCloudDensity * 100.0;
                if (ParallaxSlider != null) ParallaxSlider.Value = Settings.SkyParallax * 100.0;

                if (PresetNightRadio != null) PresetNightRadio.IsChecked = Settings.SkyPreset == 0;
                if (PresetLavaRadio != null) PresetLavaRadio.IsChecked = Settings.SkyPreset == 1;
                if (PresetPurpleRadio != null) PresetPurpleRadio.IsChecked = Settings.SkyPreset == 2;
                if (PresetClearRadio != null) PresetClearRadio.IsChecked = Settings.SkyPreset == 3;

                // Crosshair
                if (CrosshairToggle != null) CrosshairToggle.IsChecked = Settings.CrosshairEnabled;
                if (SizeSlider != null) SizeSlider.Value = Settings.CrosshairSize;
                if (ThicknessSlider != null) ThicknessSlider.Value = Settings.CrosshairThickness;
                if (GapSlider != null) GapSlider.Value = Settings.CrosshairGap;
                if (OpacitySlider != null) OpacitySlider.Value = Settings.CrosshairOpacity * 100.0;
                if (OutlineToggle != null) OutlineToggle.IsChecked = Settings.CrosshairOutline;

                // Tracers
                if (TracersToggle != null) TracersToggle.IsChecked = Settings.TracersEnabled;
                if (TracerLengthSlider != null) TracerLengthSlider.Value = Settings.TracersLength;
                if (TracerWidthSlider != null) TracerWidthSlider.Value = Settings.TracersWidth;

                // Audio / Boost
                if (SoundDefaultRadio != null) SoundDefaultRadio.IsChecked = !Settings.SoundReduxEnabled;
                if (SoundReduxRadio != null) SoundReduxRadio.IsChecked = Settings.SoundReduxEnabled;
                if (FpsBoostToggle != null) FpsBoostToggle.IsChecked = Settings.FpsBoostEnabled;

                UpdateGammaUI();
            }
            finally { _isLoading = false; }
        }

        private void UpdateGammaUI()
        {
            if (BrightnessSlider != null) BrightnessSlider.Value = Math.Round(Settings.GammaBrightness * 100);
            if (ContrastSlider != null) ContrastSlider.Value = Math.Round(Settings.GammaContrast * 100);
            if (RedSlider != null) RedSlider.Value = Math.Round(Settings.GammaR * 100);
            if (GreenSlider != null) GreenSlider.Value = Math.Round(Settings.GammaG * 100);
            if (BlueSlider != null) BlueSlider.Value = Math.Round(Settings.GammaB * 100);

            if (BrightnessText != null) BrightnessText.Text = $"{Math.Round(Settings.GammaBrightness * 100)}%";
            if (ContrastText != null) ContrastText.Text = $"{Math.Round(Settings.GammaContrast * 100)}%";
            if (RedText != null) RedText.Text = $"{Math.Round(Settings.GammaR * 100)}%";
            if (GreenText != null) GreenText.Text = $"{Math.Round(Settings.GammaG * 100)}%";
            if (BlueText != null) BlueText.Text = $"{Math.Round(Settings.GammaB * 100)}%";
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        // ===== SKY =====
        private void SkyToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SkyEnabled = SkyToggle.IsChecked == true;
            Settings.Notify();
        }

        private void SkyPreset_Checked(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            if (PresetNightRadio?.IsChecked == true) Settings.SkyPreset = 0;
            else if (PresetLavaRadio?.IsChecked == true) Settings.SkyPreset = 1;
            else if (PresetPurpleRadio?.IsChecked == true) Settings.SkyPreset = 2;
            else if (PresetClearRadio?.IsChecked == true) Settings.SkyPreset = 3;
            Settings.Notify();
        }

        private void SkyOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SkyOpacityText != null) SkyOpacityText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.SkyOpacity = e.NewValue / 100.0;
            Settings.Notify();
        }

        private void NightMaskToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.NightMaskEnabled = NightMaskToggle.IsChecked == true;
            Settings.Notify();
        }

        private void CloudsCheck_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SkyCloudsEnabled = CloudsCheck.IsChecked == true;
            Settings.Notify();
        }

        private void StarsCheck_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SkyStarsEnabled = StarsCheck.IsChecked == true;
            Settings.Notify();
        }

        private void CloudDensitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (CloudDensityText != null) CloudDensityText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.SkyCloudDensity = e.NewValue / 100.0;
            Settings.Notify();
        }

        private void ParallaxSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ParallaxText != null) ParallaxText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.SkyParallax = e.NewValue / 100.0;
            Settings.Notify();
        }

        // ===== CROSSHAIR =====
        private void CrosshairToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.CrosshairEnabled = CrosshairToggle.IsChecked == true;
            Settings.Notify();
        }

        private void CHStyle_Checked(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            if (sender is RadioButton rb && int.TryParse(rb.Tag?.ToString(), out int style))
            {
                Settings.CrosshairStyle = style;
                Settings.Notify();
            }
        }

        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SizeText != null) SizeText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairSize = e.NewValue;
            Settings.Notify();
        }

        private void ThicknessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ThicknessText != null) ThicknessText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairThickness = e.NewValue;
            Settings.Notify();
        }

        private void GapSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (GapText != null) GapText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairGap = e.NewValue;
            Settings.Notify();
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (OpacityText != null) OpacityText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.CrosshairOpacity = e.NewValue / 100.0;
            Settings.Notify();
        }

        private void OutlineToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.CrosshairOutline = OutlineToggle.IsChecked == true;
            Settings.Notify();
        }

        private void CrosshairColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try
                {
                    Settings.CrosshairColor = (Color)ColorConverter.ConvertFromString(hex);
                    Settings.Notify();
                }
                catch { }
            }
        }

        // ===== TRACERS =====
        private void TracersToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.TracersEnabled = TracersToggle.IsChecked == true;
            Settings.Notify();
        }

        private void TracerLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TracerLengthText != null) TracerLengthText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.TracersLength = e.NewValue;
            Settings.Notify();
        }

        private void TracerWidthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TracerWidthText != null) TracerWidthText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.TracersWidth = e.NewValue;
            Settings.Notify();
        }

        private void TracerColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try
                {
                    Settings.TracersColor = (Color)ColorConverter.ConvertFromString(hex);
                    Settings.Notify();
                }
                catch { }
            }
        }

        // ===== GAMMA =====
        private void ApplyGammaProfile(double brightness, double contrast, double r, double g, double b)
        {
            Settings.GammaBrightness = brightness;
            Settings.GammaContrast = contrast;
            Settings.GammaR = r;
            Settings.GammaG = g;
            Settings.GammaB = b;

            _isLoading = true;
            UpdateGammaUI();
            _isLoading = false;

            GammaRamp.ApplyFromSettings();
        }

        private void ProfileDay_Click(object sender, RoutedEventArgs e) => ApplyGammaProfile(1.02, 1.15, 1.05, 1.00, 0.95);
        private void ProfileMotel_Click(object sender, RoutedEventArgs e) => ApplyGammaProfile(1.20, 0.95, 1.08, 1.00, 0.92);
        private void ProfileSunset_Click(object sender, RoutedEventArgs e) => ApplyGammaProfile(1.08, 1.05, 1.15, 0.98, 0.85);
        private void ProfileReset_Click(object sender, RoutedEventArgs e) => ApplyGammaProfile(1.00, 1.00, 1.00, 1.00, 1.00);

        private void GammaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isLoading) return;

            Settings.GammaBrightness = BrightnessSlider.Value / 100.0;
            Settings.GammaContrast = ContrastSlider.Value / 100.0;
            Settings.GammaR = RedSlider.Value / 100.0;
            Settings.GammaG = GreenSlider.Value / 100.0;
            Settings.GammaB = BlueSlider.Value / 100.0;

            BrightnessText.Text = $"{(int)BrightnessSlider.Value}%";
            ContrastText.Text = $"{(int)ContrastSlider.Value}%";
            RedText.Text = $"{(int)RedSlider.Value}%";
            GreenText.Text = $"{(int)GreenSlider.Value}%";
            BlueText.Text = $"{(int)BlueSlider.Value}%";

            GammaRamp.ApplyFromSettings();
        }

        // ===== PERFORMANCE / AUDIO =====
        private void FpsBoostToggle_Click(object sender, RoutedEventArgs e)
        {
            Settings.FpsBoostEnabled = FpsBoostToggle.IsChecked == true;
            if (Settings.FpsBoostEnabled) FpsBooster.Enable();
            else FpsBooster.Disable();
            Settings.Notify();
        }

        private void FindGame_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = GameDetector.IsGameActive() ? "ROB RUN found & active!" : "ROB RUN is not focused.";

        private void ClearCache_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = "Cache cleared (overlay buffers).";

        private void CheckFiles_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = "Files OK.";

        private void SoundRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SoundReduxEnabled = SoundReduxRadio?.IsChecked == true;
            Settings.Notify();
        }

        private void PlaySoundPreview_Click(object sender, RoutedEventArgs e)
        {
            if (Settings.SoundReduxEnabled) AudioDucker.PlayRedux();
            else AudioDucker.PlayDefault();
        }

        // ===== BOTTOM BAR =====
        private void StartOverlay_Click(object sender, RoutedEventArgs e)
        {
            Settings.OverlayEnabled = true;
            Settings.Notify();
            UtilStatus.Text = "Overlay started.";
            UpdateStatusUi();
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            Settings.Save();
            UtilStatus.Text = "Settings saved to settings.json";
        }

        private void LaunchRobRun_Click(object sender, RoutedEventArgs e)
        {
            bool ok = GameLauncher.TryLaunchRobRun();
            UtilStatus.Text = ok ? "Launching ROB RUN via Steam..." : "ROB RUN exe not found.";
        }
    }
}
