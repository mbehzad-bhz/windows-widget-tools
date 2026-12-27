using System.Net.Http;
using System.Windows;
using System.Windows.Threading;

namespace WorldClock;

public partial class App : Application
{
    private const string ShowEvent = @"Local\WorldClockWidget";
    private const string QuitEvent = @"Local\WorldClockWidget.Quit";

    private EventWaitHandle? _showRequest;
    private EventWaitHandle? _quitRequest;
    private TrayIcon? _trayIcon;
    private readonly UpdateStatus _updates =
        new(new Updater(new HttpClient(), typeof(App).Assembly.GetName().Version!));
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromSeconds(10) };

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

        var window = new MainWindow(_updates);
        _trayIcon = new TrayIcon(
            window.BringForward,
            StorePackage.IsCurrent ? null : () => CheckForUpdates(asked: true),
            Shutdown);
        window.Show();
        OnRequest(_showRequest, window.BringForward);
        OnRequest(_quitRequest, Shutdown);

        if (StorePackage.IsCurrent)
            return;

        // First shortly after the start, when the network is likely to be ready, then a few times a day.
        _updateTimer.Tick += (_, _) =>
        {
            _updateTimer.Interval = TimeSpan.FromHours(6);
            CheckForUpdates(asked: false);
        };
        _updateTimer.Start();
    }

    private async void CheckForUpdates(bool asked)
    {
        var check = await _updates.CheckAsync();
        if (check?.Version is { } version && (check.IsNew || asked))
            _trayIcon?.Notify($"Version {version} is available. Open Desk Tools Widgets to update.");
        else if (asked)
            _trayIcon?.Notify(check is null
                ? "Could not check for updates. Try again later."
                : $"You have the latest version ({_updates.Current}).");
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
