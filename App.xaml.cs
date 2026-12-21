using System.Windows;

namespace ROBRUNRedux
{
    public partial class App : Application
    {
        private OverlayWindow _overlay;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            GammaRamp.CaptureOriginal();

            _overlay = new OverlayWindow();
            _overlay.Show();

            var main = new MainWindow();
            MainWindow = main;
            main.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            GammaRamp.Reset();
            base.OnExit(e);
        }
    }
}
