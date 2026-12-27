using System.Diagnostics;
using Microsoft.Win32;
using Windows.ApplicationModel;

namespace WorldClock;

/// <summary>Whether the widget starts with Windows for this user.</summary>
public static class StartupEntry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WorldClock";
    private const string StoreTaskId = "WorldClockStartup"; // Also in store\AppxManifest.xml.

    private static string Command => $"\"{Environment.ProcessPath}\"";

    public static async Task<bool> IsEnabledAsync()
    {
        if (StorePackage.IsCurrent)
        {
            var task = await StartupTask.GetAsync(StoreTaskId);
            return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task SetAsync(bool enabled)
    {
        if (StorePackage.IsCurrent)
        {
            var task = await StartupTask.GetAsync(StoreTaskId);
            if (!enabled)
                task.Disable();
            else if (await task.RequestEnableAsync() == StartupTaskState.DisabledByUser)
                // Once turned off in Windows Settings, it can be turned on only there.
                Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })?.Dispose();
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(ValueName, Command);
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
