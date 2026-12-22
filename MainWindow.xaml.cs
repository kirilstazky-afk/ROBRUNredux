using System.Windows;

namespace ROBRUNRedux
{
    public partial class MainWindow : Window
    {
        public AppSettings Settings { get; } = new AppSettings();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void SaveSettings()
        {
            Settings.EnableCustomSky = ChkSky.IsChecked == true;
            Settings.CloudDensity = SldCloud.Value;
            Settings.ParallaxSpeed = SldParallax.Value;
            Settings.GammaBrightness = SldGamma.Value / 100.0;
            Settings.BlueShift = SldBlue.Value;
            Settings.OverlayFps = (int)SldOverlayFps.Value;
            Settings.DuckExternalAudio = ChkDuck.IsChecked == true;
        }
    }
}
