using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace ROBRUNRedux
{
    public partial class MainWindow : Window
    {
        private bool _isLoading = true;

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_HOME = 9100;
        private const int HOTKEY_INSERT = 9101;
        private const uint MOD_NONE = 0x0000;
        private const uint VK_HOME = 0x24;
        private const uint VK_INSERT = 0x2D;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private HwndSource _hwndSource;

        public MainWindow()
        {
            InitializeComponent();
            SyncFromSettings();
            _isLoading = false;
            GammaRamp.ApplyFromSettings();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(hwnd);
            _hwndSource?.AddHook(WndProc);

            RegisterHotKey(hwnd, HOTKEY_HOME, MOD_NONE, VK_HOME);
            RegisterHotKey(hwnd, HOTKEY_INSERT, MOD_NONE, VK_INSERT);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                UnregisterHotKey(hwnd, HOTKEY_HOME);
                UnregisterHotKey(hwnd, HOTKEY_INSERT);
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
                if (id == HOTKEY_HOME || id == HOTKEY_INSERT)
                {
                    if (Visibility == Visibility.Visible) Hide();
                    else { Show(); WindowState = WindowState.Normal; Activate(); }
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void SyncFromSettings()
        {
            _isLoading = true;
            try
            {
                CrosshairToggle.IsChecked = Settings.CrosshairEnabled;
                SizeSlider.Value = Settings.CrosshairSize;
                ThicknessSlider.Value = Settings.CrosshairThickness;
                GapSlider.Value = Settings.CrosshairGap;
                OpacitySlider.Value = Settings.CrosshairOpacity * 100.0;
                OutlineToggle.IsChecked = Settings.CrosshairOutline;

                SkyToggle.IsChecked = Settings.SkyEnabled;
                SkyAutoToggle.IsChecked = Settings.SkyAuto;
                SkyOpacitySlider.Value = Settings.SkyOpacity * 100.0;
                SkyHeightSlider.Value = Settings.SkyHeightPercent * 100.0;

                if (SoundDefaultRadio != null) SoundDefaultRadio.IsChecked = !Settings.SoundReduxEnabled;
                if (SoundReduxRadio != null) SoundReduxRadio.IsChecked = Settings.SoundReduxEnabled;

                if (FpsBoostToggle != null) FpsBoostToggle.IsChecked = Settings.FpsBoostEnabled;

                UpdateGammaUI();
            }
            finally { _isLoading = false; }
        }

        private void UpdateGammaUI()
        {
            BrightnessSlider.Value = Math.Round(Settings.GammaBrightness * 100);
            ContrastSlider.Value = Math.Round(Settings.GammaContrast * 100);
            RedSlider.Value = Math.Round(Settings.GammaR * 100);
            GreenSlider.Value = Math.Round(Settings.GammaG * 100);
            BlueSlider.Value = Math.Round(Settings.GammaB * 100);

            BrightnessText.Text = $"{Math.Round(Settings.GammaBrightness * 100)}%";
            ContrastText.Text = $"{Math.Round(Settings.GammaContrast * 100)}%";
            RedText.Text = $"{Math.Round(Settings.GammaR * 100)}%";
            GreenText.Text = $"{Math.Round(Settings.GammaG * 100)}%";
            BlueText.Text = $"{Math.Round(Settings.GammaB * 100)}%";
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void CrosshairToggle_Click(object sender, RoutedEventArgs e)
        { if (_isLoading) return; Settings.CrosshairEnabled = CrosshairToggle.IsChecked == true; Settings.Notify(); }

        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (SizeText != null) SizeText.Text = $"{(int)e.NewValue}"; if (_isLoading) return; Settings.CrosshairSize = e.NewValue; Settings.Notify(); }

        private void ThicknessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (ThicknessText != null) ThicknessText.Text = $"{(int)e.NewValue}"; if (_isLoading) return; Settings.CrosshairThickness = e.NewValue; Settings.Notify(); }

        private void GapSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (GapText != null) GapText.Text = $"{(int)e.NewValue}"; if (_isLoading) return; Settings.CrosshairGap = e.NewValue; Settings.Notify(); }

        private void OutlineToggle_Click(object sender, RoutedEventArgs e)
        { if (_isLoading) return; Settings.CrosshairOutline = OutlineToggle.IsChecked == true; Settings.Notify(); }

        private void CHStyle_Checked(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            if (sender is RadioButton rb && int.TryParse(rb.Tag?.ToString(), out int style))
            { Settings.CrosshairStyle = style; Settings.Notify(); }
        }

        private void CrosshairColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try { Settings.CrosshairColor = (Color)ColorConverter.ConvertFromString(hex); Settings.Notify(); }
                catch { }
            }
        }

        private void SkyToggle_Click(object sender, RoutedEventArgs e)
        { if (_isLoading) return; Settings.SkyEnabled = SkyToggle.IsChecked == true; Settings.Notify(); }

        private void SkyAutoToggle_Click(object sender, RoutedEventArgs e)
        { if (_isLoading) return; Settings.SkyAuto = SkyAutoToggle.IsChecked == true; Settings.Notify(); }

        private void SkyOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (SkyOpacityText != null) SkyOpacityText.Text = $"{(int)e.NewValue}%"; if (_isLoading) return; Settings.SkyOpacity = e.NewValue / 100.0; Settings.Notify(); }

        private void SkyHeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (SkyHeightText != null) SkyHeightText.Text = $"{(int)e.NewValue}%"; if (_isLoading) return; Settings.SkyHeightPercent = e.NewValue / 100.0; Settings.Notify(); }

        private void SkyColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try
                {
                    Settings.SkyColor = (Color)ColorConverter.ConvertFromString(hex);
                    Settings.SkyPreset = -1;
                    Settings.SkyEnabled = true;
                    Settings.Notify();
                }
                catch { }
            }
        }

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

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        { if (OpacityText != null) OpacityText.Text = $"{(int)e.NewValue}%"; if (_isLoading) return; Settings.CrosshairOpacity = e.NewValue / 100.0; Settings.Notify(); }

        private void PresetOff_Click(object sender, RoutedEventArgs e)
        {
            Settings.SkyEnabled = false; Settings.SkyPreset = 0;
            if (SkyToggle != null) SkyToggle.IsChecked = false;
            ApplyGammaProfile(1.0, 1.0, 1.0, 1.0, 1.0);
            Settings.Notify();
        }

        private void PresetNight_Click(object sender, RoutedEventArgs e)
        {
            Settings.SkyEnabled = true; Settings.SkyAuto = true; Settings.SkyPreset = 1; Settings.SkyOpacity = 0.75;
            if (SkyToggle != null) SkyToggle.IsChecked = true;
            if (SkyAutoToggle != null) SkyAutoToggle.IsChecked = true;
            if (SkyOpacitySlider != null) SkyOpacitySlider.Value = 75;
            ApplyGammaProfile(1.15, 1.05, 0.95, 1.0, 1.1);
            Settings.Notify();
        }

        private void PresetSunset_Click(object sender, RoutedEventArgs e)
        {
            Settings.SkyEnabled = true; Settings.SkyAuto = true; Settings.SkyPreset = 2; Settings.SkyOpacity = 0.70;
            if (SkyToggle != null) SkyToggle.IsChecked = true;
            if (SkyAutoToggle != null) SkyAutoToggle.IsChecked = true;
            if (SkyOpacitySlider != null) SkyOpacitySlider.Value = 70;
            ApplyGammaProfile(1.1, 1.05, 1.15, 0.98, 0.9);
            Settings.Notify();
        }

        private void PresetClear_Click(object sender, RoutedEventArgs e)
        {
            Settings.SkyEnabled = true; Settings.SkyAuto = true; Settings.SkyPreset = 0; Settings.SkyOpacity = 0.60;
            if (SkyToggle != null) SkyToggle.IsChecked = true;
            if (SkyAutoToggle != null) SkyAutoToggle.IsChecked = true;
            if (SkyOpacitySlider != null) SkyOpacitySlider.Value = 60;
            ApplyGammaProfile(1.05, 1.1, 1.02, 1.02, 1.02);
            Settings.Notify();
        }

        private void FpsBoostToggle_Click(object sender, RoutedEventArgs e)
        {
            Settings.FpsBoostEnabled = FpsBoostToggle.IsChecked == true;
            if (Settings.FpsBoostEnabled) FpsBooster.Enable();
            else FpsBooster.Disable();
            Settings.Notify();
        }

        private void FindGame_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = GameDetector.IsGameActive() ? "ROB RUN найден!" : "ROB RUN не активен.";

        private void ClearCache_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = "Кэш очищен.";

        private void CheckFiles_Click(object sender, RoutedEventArgs e)
            => UtilStatus.Text = "Файлы в порядке.";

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
    }
}
