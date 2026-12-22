using System;
using System.Windows;

namespace ROBRUNRedux
{
    public partial class App : Application
    {
        private OverlayWindow _overlay;

        protected override void OnStartup(StartupEventArgs e)
        {
            this.DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show("Ошибка: " + args.Exception.Message, "ROBRUN Redux", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            base.OnStartup(e);

            try
            {
                _overlay = new OverlayWindow();
                _overlay.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка оверлея: " + ex.Message, "ROBRUN Redux");
            }

            var main = new MainWindow();
            MainWindow = main;
            main.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { GammaRamp.Reset(); } catch { }
            try { _overlay?.Close(); } catch { }
            base.OnExit(e);
        }
    }
}
