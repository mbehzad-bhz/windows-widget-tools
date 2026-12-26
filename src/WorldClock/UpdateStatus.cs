using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace WorldClock;

/// <summary>What the widget shows about updates, and the steps behind its Update button.</summary>
public sealed class UpdateStatus(Updater updater, Func<string, Task>? runInstaller = null) : INotifyPropertyChanged
{
    private static readonly TimeSpan DownloadLimit = TimeSpan.FromMinutes(20);

    private readonly Func<string, Task> _runInstaller = runInstaller ?? RunInstallerAsync;
    private Release? _release;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The line in the widget, or null when there is nothing to say.</summary>
    public string? Message { get; private set; }

    public bool CanInstall { get; private set; }

    public Version Current => updater.Current;

    /// <summary>Looks for a new version. Null means that GitHub could not be asked.</summary>
    public async Task<UpdateCheck?> CheckAsync()
    {
        if (_release is not null && !CanInstall)
            return new UpdateCheck(_release.Version, IsNew: false); // Already being installed.
        try
        {
            if (await updater.FindAsync() is not { } release)
                return new UpdateCheck(null, IsNew: false);
            var isNew = release.Version != _release?.Version;
            _release = release;
            Show($"Version {release.Version} is available", canInstall: true);
            return new UpdateCheck(release.Version, isNew);
        }
        catch (Exception e) when (IsExpected(e))
        {
            return null; // Offline, for example. The next check tries again.
        }
    }

    public async Task InstallAsync()
    {
        if (_release is null || !CanInstall)
            return;
        Show("Downloading update…", canInstall: false);
        try
        {
            using var limit = new CancellationTokenSource(DownloadLimit);
            var progress = new Progress<double>(p =>
            {
                if (!CanInstall && p < 1)
                    Show($"Downloading update… {(int)(p * 100)}%", canInstall: false);
            });
            var installer = await updater.DownloadAsync(_release, progress, limit.Token);
            Show("Installing update…", canInstall: false);
            // The installer closes this program, so what follows is reached only when it did not work.
            await _runInstaller(installer);
        }
        catch (Exception e) when (IsExpected(e))
        {
        }
        Show("The update did not work", canInstall: true);
    }

    private static async Task RunInstallerAsync(string path)
    {
        using var setup = Process.Start(
            new ProcessStartInfo(path, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1") { UseShellExecute = false });
        if (setup is not null)
            await setup.WaitForExitAsync();
    }

    private static bool IsExpected(Exception e) => e
        is HttpRequestException or OperationCanceledException or JsonException
        or IOException or InvalidDataException or UnauthorizedAccessException or Win32Exception;

    private void Show(string message, bool canInstall)
    {
        Message = message;
        CanInstall = canInstall;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }
}

/// <param name="Version">The newer version, or null when this one is up to date.</param>
/// <param name="IsNew">Whether this is the first time the version was seen.</param>
public sealed record UpdateCheck(Version? Version, bool IsNew);
