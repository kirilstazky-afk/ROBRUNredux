using System.Windows;

namespace ROBRUNRedux
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var overlay = new OverlayWindow();
            overlay.Show();

            var main = new MainWindow();
            MainWindow = main;
            main.Show();
        }
    }
}
