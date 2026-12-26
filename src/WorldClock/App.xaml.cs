using System.Windows;

namespace WorldClock;

public partial class App : Application
{
    private const string ShowEvent = @"Local\WorldClockWidget";
    private const string QuitEvent = @"Local\WorldClockWidget.Quit";

    private EventWaitHandle? _showRequest;
    private EventWaitHandle? _quitRequest;
    private TrayIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The installer uses this before it replaces or deletes the program.
        if (e.Args.Contains("--quit"))
        {
            QuitRunningWidget();
            Shutdown();
            return;
        }

        _showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEvent, out var isFirst);
        if (!isFirst)
        {
            // Starting the widget again shows the one that is already running.
            _showRequest.Set();
            Shutdown();
            return;
        }
        _quitRequest = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEvent);

        var window = new MainWindow();
        _trayIcon = new TrayIcon(window.BringForward, Shutdown);
        window.Show();
        OnRequest(_showRequest, window.BringForward);
        OnRequest(_quitRequest, Shutdown);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void OnRequest(EventWaitHandle request, Action action) =>
        ThreadPool.RegisterWaitForSingleObject(
            request, (_, _) => Dispatcher.BeginInvoke(action), null, Timeout.Infinite, executeOnlyOnce: false);

    private static void QuitRunningWidget()
    {
        if (!EventWaitHandle.TryOpenExisting(QuitEvent, out var quit))
            return;
        using (quit)
            quit.Set();

        // The name disappears with the process that owns it.
        for (var i = 0; i < 50 && EventWaitHandle.TryOpenExisting(ShowEvent, out var running); i++)
        {
            running.Dispose();
            Thread.Sleep(100);
        }
    }
}
