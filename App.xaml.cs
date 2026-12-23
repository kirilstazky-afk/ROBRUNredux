using System.Windows;

namespace ROBRUNRedux
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var splash = new SplashWindow();
            splash.Completed += (_, __) =>
            {
                var overlay = new OverlayWindow();
                overlay.Show();

                var main = new MainWindow();
                MainWindow = main;
                main.Show();

                ShutdownMode = ShutdownMode.OnMainWindowClose;
            };
            splash.Show();
        }
    }
}
