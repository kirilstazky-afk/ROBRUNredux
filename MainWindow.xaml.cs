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
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        bool _isLoading = true;

        public MainWindow()
        {
            InitializeComponent();
            SkyAutoToggle.IsChecked = Settings.SkyAuto;
            CrosshairToggle.IsChecked = Settings.CrosshairEnabled;
            OutlineToggle.IsChecked = Settings.CrosshairOutline;
            _isLoading = false;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr h = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(h).AddHook(WndProc);
            RegisterHotKey(h, 9100, 0, 0x24); // Home
            RegisterHotKey(h, 9101, 0, 0x2D); // Insert
        }

        IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x0312)
            {
                if (IsVisible) Hide();
                else { Show(); WindowState = WindowState.Normal; Activate(); }
                handled = true;
            }
            return IntPtr.Zero;
        }

        protected override void OnClosed(EventArgs e)
        {
            FpsBooster.Shutdown();
            GammaRamp.Reset();
            base.OnClosed(e);
        }

        void Apply(Action change) { if (_isLoading) return; change(); Settings.Notify(); }
        static void SetText(TextBlock t, double v) { if (t != null) t.Text = ((int)v).ToString(); }

        void Header_MouseDown(object s, MouseButtonEventArgs e) => DragMove();
        void Close_Click(object s, RoutedEventArgs e) => Close();
        void Minimize_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        void CrosshairToggle_Click(object s, RoutedEventArgs e) => Apply(() => Settings.CrosshairEnabled = CrosshairToggle.IsChecked == true);
        void OutlineToggle_Click(object s, RoutedEventArgs e) => Apply(() => Settings.CrosshairOutline = OutlineToggle.IsChecked == true);
        void CHStyle_Checked(object s, RoutedEventArgs e) => Apply(() => Settings.CrosshairStyle = int.Parse((string)((RadioButton)s).Tag));
        void SizeSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(SizeText, e.NewValue); Apply(() => Settings.CrosshairSize = e.NewValue); }
        void ThicknessSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(ThicknessText, e.NewValue); Apply(() => Settings.CrosshairThickness = e.NewValue); }
        void GapSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(GapText, e.NewValue); Apply(() => Settings.CrosshairGap = e.NewValue); }
        void OpacitySlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(OpacityText, e.NewValue); Apply(() => Settings.CrosshairOpacity = e.NewValue / 100); }
        void CrosshairColor_Click(object s, MouseButtonEventArgs e) => Apply(() => Settings.CrosshairColor = ColorOf(s));
        static Color ColorOf(object s) => (Color)ColorConverter.ConvertFromString((string)((Border)s).Tag);

        void SkyToggle_Click(object s, RoutedEventArgs e) => Apply(() => Settings.SkyEnabled = SkyToggle.IsChecked == true);
        void SkyAutoToggle_Click(object s, RoutedEventArgs e) => Apply(() => Settings.SkyAuto = SkyAutoToggle.IsChecked == true);
        void SkyOpacitySlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(SkyOpacityText, e.NewValue); Apply(() => Settings.SkyOpacity = e.NewValue / 100); }
        void SkyHeightSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e) { SetText(SkyHeightText, e.NewValue); Apply(() => Settings.SkyHeightPercent = e.NewValue / 100); }
        void SkyColor_Click(object s, MouseButtonEventArgs e)
        {
            SkyToggle.IsChecked = true;
            Apply(() => { Settings.SkyColor = ColorOf(s); Settings.SkyPreset = -1; Settings.SkyEnabled = true; });
        }

        void Preset(bool sky, int preset, double brightness, double r, double b)
        {
            SkyToggle.IsChecked = sky;
            Apply(() => { Settings.SkyEnabled = sky; Settings.SkyPreset = preset; });
            Gamma(brightness, 1.05, r, 1, b);
        }
        void PresetOff_Click(object s, RoutedEventArgs e) { Preset(false, -1, 1, 1, 1); Gamma(1, 1, 1, 1, 1); }
        void PresetNight_Click(object s, RoutedEventArgs e) => Preset(true, 1, 1.15, 0.95, 1.1);
        void PresetSunset_Click(object s, RoutedEventArgs e) => Preset(true, 2, 1.08, 1.12, 0.9);
        void PresetClear_Click(object s, RoutedEventArgs e) => Preset(true, 0, 1.05, 1.02, 1.02);

        void Gamma(double brightness, double contrast, double r, double g, double b)
        {
            _isLoading = true;
            BrightnessSlider.Value = brightness * 100; ContrastSlider.Value = contrast * 100;
            RedSlider.Value = r * 100; GreenSlider.Value = g * 100; BlueSlider.Value = b * 100;
            _isLoading = false;
            GammaSlider_ValueChanged(null, null);
        }
        void ProfileDay_Click(object s, RoutedEventArgs e) => Gamma(1.02, 1.15, 1.05, 1, 0.95);
        void ProfileMotel_Click(object s, RoutedEventArgs e) => Gamma(1.2, 0.95, 1.08, 1, 0.92);
        void ProfileSunset_Click(object s, RoutedEventArgs e) => Gamma(1.08, 1.05, 1.15, 0.98, 0.85);
        void ProfileReset_Click(object s, RoutedEventArgs e) => Gamma(1, 1, 1, 1, 1);

        void GammaSlider_ValueChanged(object s, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isLoading) return;
            Settings.GammaBrightness = BrightnessSlider.Value / 100;
            Settings.GammaContrast = ContrastSlider.Value / 100;
            Settings.GammaR = RedSlider.Value / 100;
            Settings.GammaG = GreenSlider.Value / 100;
            Settings.GammaB = BlueSlider.Value / 100;
            SetText(BrightnessText, BrightnessSlider.Value); SetText(ContrastText, ContrastSlider.Value);
            SetText(RedText, RedSlider.Value); SetText(GreenText, GreenSlider.Value); SetText(BlueText, BlueSlider.Value);
            GammaRamp.ApplyFromSettings();
        }

        void SoundRadio_Checked(object s, RoutedEventArgs e) => Apply(() => Settings.SoundReduxEnabled = SoundReduxRadio.IsChecked == true);
        void PlaySoundPreview_Click(object s, RoutedEventArgs e) => AudioDucker.PlayRedux();
        void FpsBoostToggle_Click(object s, RoutedEventArgs e)
        {
            Settings.FpsBoostEnabled = FpsBoostToggle.IsChecked == true;
            if (Settings.FpsBoostEnabled) FpsBooster.Enable(); else FpsBooster.Disable();
        }
        void FindGame_Click(object s, RoutedEventArgs e) =>
            UtilStatus.Text = GameDetector.IsGameActive() ? "ROB RUN найден!" : "ROB RUN не активен.";
    }
}
