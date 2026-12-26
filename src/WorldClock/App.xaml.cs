using System.Windows;

namespace WorldClock;

public partial class App : Application
{
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _singleInstance = new Mutex(true, @"Local\WorldClockWidget", out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
