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

        // ---- Win32 HotKeys ----
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_NONE = 0x0000;

        private const int HOTKEY_F1 = 9001;
        private const int HOTKEY_F2 = 9002;
        private const int HOTKEY_F3 = 9003;
        private const int HOTKEY_F4 = 9004;
        private const int HOTKEY_INS = 9005;

        private const uint VK_F1 = 0x70;
        private const uint VK_F2 = 0x71;
        private const uint VK_F3 = 0x72;
        private const uint VK_F4 = 0x73;
        private const uint VK_INSERT = 0x2D;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private HwndSource _hwndSource;

        public MainWindow()
        {
            InitializeComponent();
            SyncSlidersFromSettings();
            _isLoading = false;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(hwnd);
            _hwndSource?.AddHook(WndProc);

            RegisterHotKey(hwnd, HOTKEY_F1, MOD_NONE, VK_F1);
            RegisterHotKey(hwnd, HOTKEY_F2, MOD_NONE, VK_F2);
            RegisterHotKey(hwnd, HOTKEY_F3, MOD_NONE, VK_F3);
            RegisterHotKey(hwnd, HOTKEY_F4, MOD_NONE, VK_F4);
            RegisterHotKey(hwnd, HOTKEY_INS, MOD_NONE, VK_INSERT);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                UnregisterHotKey(hwnd, HOTKEY_F1);
                UnregisterHotKey(hwnd, HOTKEY_F2);
                UnregisterHotKey(hwnd, HOTKEY_F3);
                UnregisterHotKey(hwnd, HOTKEY_F4);
                UnregisterHotKey(hwnd, HOTKEY_INS);
                _hwndSource?.RemoveHook(WndProc);
            }
            catch { /* ignore */ }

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
                    case HOTKEY_INS:
                        Settings.CrosshairEnabled = !Settings.CrosshairEnabled;
                        if (CrosshairToggle != null)
                            CrosshairToggle.IsChecked = Settings.CrosshairEnabled;
                        Settings.Notify();
                        handled = true;
                        break;
                }
            }
            return IntPtr.Zero;
        }

        private void SyncSlidersFromSettings()
        {
            _isLoading = true;
            try
            {
                if (CrosshairToggle != null) CrosshairToggle.IsChecked = Settings.CrosshairEnabled;
                if (SizeSlider != null) SizeSlider.Value = Settings.CrosshairSize;
                if (ThicknessSlider != null) ThicknessSlider.Value = Settings.CrosshairThickness;
                if (GapSlider != null) GapSlider.Value = Settings.CrosshairGap;
                if (OpacitySlider != null) OpacitySlider.Value = Settings.CrosshairOpacity * 100.0;
                if (OutlineToggle != null) OutlineToggle.IsChecked = Settings.CrosshairOutline;

                if (SkyToggle != null) SkyToggle.IsChecked = Settings.SkyEnabled;
                if (SkyAutoToggle != null) SkyAutoToggle.IsChecked = Settings.SkyAuto;
                if (SkyOpacitySlider != null) SkyOpacitySlider.Value = Settings.SkyOpacity * 100.0;
                if (SkyHeightSlider != null) SkyHeightSlider.Value = Settings.SkyHeightPercent * 100.0;

                UpdateGammaUI();
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void UpdateGammaUI()
        {
            if (BrightnessSlider != null) BrightnessSlider.Value = Math.Round(Settings.GammaBrightness * 100.0);
            if (ContrastSlider != null) ContrastSlider.Value = Math.Round(Settings.GammaContrast * 100.0);
            if (RedSlider != null) RedSlider.Value = Math.Round(Settings.GammaR * 100.0);
            if (GreenSlider != null) GreenSlider.Value = Math.Round(Settings.GammaG * 100.0);
            if (BlueSlider != null) BlueSlider.Value = Math.Round(Settings.GammaB * 100.0);

            if (BrightnessText != null) BrightnessText.Text = $"{Math.Round(Settings.GammaBrightness * 100.0)}%";
            if (ContrastText != null) ContrastText.Text = $"{Math.Round(Settings.GammaContrast * 100.0)}%";
            if (RedText != null) RedText.Text = $"{Math.Round(Settings.GammaR * 100.0)}%";
            if (GreenText != null) GreenText.Text = $"{Math.Round(Settings.GammaG * 100.0)}%";
            if (BlueText != null) BlueText.Text = $"{Math.Round(Settings.GammaB * 100.0)}%";
        }

        // ================= CROSSHAIR HANDLERS =================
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
            if (SizeValueText != null) SizeValueText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairSize = e.NewValue;
            Settings.Notify();
        }

        private void ThicknessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ThicknessValueText != null) ThicknessValueText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairThickness = e.NewValue;
            Settings.Notify();
        }

        private void GapSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (GapValueText != null) GapValueText.Text = $"{(int)e.NewValue}";
            if (_isLoading) return;
            Settings.CrosshairGap = e.NewValue;
            Settings.Notify();
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (OpacityValueText != null) OpacityValueText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.CrosshairOpacity = e.NewValue / 100.0;
            Settings.Notify();
        }

        private void CrosshairColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try
                {
                    Settings.CrosshairColor = (Color)ColorConverter.ConvertFromString(hex);
                    if (HexInput != null) HexInput.Text = hex;
                    Settings.Notify();
                }
                catch { /* ignore */ }
            }
        }

        private void ApplyHex_Click(object sender, RoutedEventArgs e)
        {
            if (HexInput == null) return;
            string hex = HexInput.Text.Trim();
            if (!hex.StartsWith("#")) hex = "#" + hex;
            try
            {
                Settings.CrosshairColor = (Color)ColorConverter.ConvertFromString(hex);
                Settings.Notify();
            }
            catch
            {
                MessageBox.Show("Неверный формат HEX-цвета (пример: #00FF64)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OutlineToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.CrosshairOutline = OutlineToggle.IsChecked == true;
            Settings.Notify();
        }

        // ================= SKY HANDLERS =================
        private void SkyToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SkyEnabled = SkyToggle.IsChecked == true;
            Settings.Notify();
        }

        private void SkyAutoToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;
            Settings.SkyAuto = SkyAutoToggle.IsChecked == true;
            Settings.Notify();
        }

        private void SkyColor_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string hex)
            {
                try
                {
                    Settings.SkyColor = (Color)ColorConverter.ConvertFromString(hex);
                    Settings.Notify();
                }
                catch { /* ignore */ }
            }
        }

        private void SkyOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SkyOpacityText != null) SkyOpacityText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.SkyOpacity = e.NewValue / 100.0;
            Settings.Notify();
        }

        private void SkyHeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SkyHeightText != null) SkyHeightText.Text = $"{(int)e.NewValue}%";
            if (_isLoading) return;
            Settings.SkyHeightPercent = e.NewValue / 100.0;
            Settings.Notify();
        }

        // ================= GAMMA HANDLERS =================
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
            if (BrightnessSlider == null || ContrastSlider == null || RedSlider == null || GreenSlider == null || BlueSlider == null)
                return;

            Settings.GammaBrightness = BrightnessSlider.Value / 100.0;
            Settings.GammaContrast = ContrastSlider.Value / 100.0;
            Settings.GammaR = RedSlider.Value / 100.0;
            Settings.GammaG = GreenSlider.Value / 100.0;
            Settings.GammaB = BlueSlider.Value / 100.0;

            if (BrightnessText != null) BrightnessText.Text = $"{(int)BrightnessSlider.Value}%";
            if (ContrastText != null) ContrastText.Text = $"{(int)ContrastSlider.Value}%";
            if (RedText != null) RedText.Text = $"{(int)RedSlider.Value}%";
            if (GreenText != null) GreenText.Text = $"{(int)GreenSlider.Value}%";
            if (BlueText != null) BlueText.Text = $"{(int)BlueSlider.Value}%";

            GammaRamp.ApplyFromSettings();
        }
    }
}
