using Forms = System.Windows.Forms;

namespace WorldClock;

/// <summary>The icon next to the Windows clock, from which the widget is opened and closed.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon(Action open, Action? checkForUpdates, Action exit)
    {
        var startup = new Forms.ToolStripMenuItem("Start with Windows");
        startup.Click += async (_, _) => await StartupEntry.SetAsync(!startup.Checked);

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => open());
        menu.Items.Add(startup);
        if (checkForUpdates is not null)
            menu.Items.Add("Check for updates", null, (_, _) => checkForUpdates());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => exit());
        menu.Opening += async (_, _) => startup.Checked = await StartupEntry.IsEnabledAsync();

        using var image = typeof(TrayIcon).Assembly.GetManifestResourceStream("WorldClock.ico")!;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(image, Forms.SystemInformation.SmallIconSize),
            Text = "Desk Tools Widgets",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                open();
        };
        _icon.BalloonTipClicked += (_, _) => open();
    }

    public void Notify(string message) =>
        _icon.ShowBalloonTip(10_000, "Desk Tools Widgets", message, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        // Hidden first, or Windows keeps showing the icon until the pointer passes over it.
        _icon.Visible = false;
        _icon.Dispose();
    }
}
