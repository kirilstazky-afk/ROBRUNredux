using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace ROBRUNRedux
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                base.OnStartup(e);

                DispatcherUnhandledException += OnDispatcherUnhandledException;
                AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

                ShutdownMode = ShutdownMode.OnExplicitShutdown;

                var splash = new SplashWindow();
                splash.Completed += (_, __) => OpenMainWindows();
                splash.Show();
            }
            catch (Exception ex)
            {
                ShowFatal(ex);
            }
        }

        private void OpenMainWindows()
        {
            try
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;

                var main = new MainWindow();
                MainWindow = main;
                main.Show();

                var overlay = new OverlayWindow();
                overlay.Show();

                ShutdownMode = ShutdownMode.OnMainWindowClose;
            }
            catch (Exception ex)
            {
                ShowFatal(ex);
            }
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            ShowFatal(e.Exception);
            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
                ShowFatal(ex);
        }

        private static void ShowFatal(Exception ex)
        {
            try
            {
                string logPath = Path.Combine(AppContext.BaseDirectory, "crash.log");
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n\r\n");
            }
            catch { }

            try
            {
                MessageBox.Show(
                    ex.ToString(),
                    "ROBRUNRedux — Ошибка запуска",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch { }
        }
    }
}
