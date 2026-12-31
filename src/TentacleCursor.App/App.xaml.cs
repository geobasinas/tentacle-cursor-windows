using System.Windows;

namespace TentacleCursor.App;

public partial class App : System.Windows.Application
{
    private OverlayWindow? _overlay;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _overlay = new OverlayWindow();
        _overlay.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _overlay?.Close();
        base.OnExit(e);
    }
}
