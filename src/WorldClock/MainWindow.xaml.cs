using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WorldClock;

public partial class MainWindow : Window
{
    private readonly Settings _settings = Settings.Load(Settings.DefaultPath);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CityList _cities;
    private readonly RowReorder _reorder;

    private readonly UpdateStatus _updates;

    public MainWindow(UpdateStatus updates)
    {
        _updates = updates;
        _cities = new CityList(_settings.CityIds);
        UpdateRows();
        DataContext = _cities;
        InitializeComponent();
        UpdateBar.DataContext = updates;
        _reorder = new RowReorder(Rows, _cities, Save);
        Topmost = _settings.AlwaysOnTop;

        _timer.Tick += (_, _) => UpdateRows();
        _timer.Start();
        SystemEvents.TimeChanged += OnSystemTimeChanged;
        Loaded += (_, _) => PlaceOnScreen();
        Closed += (_, _) => SystemEvents.TimeChanged -= OnSystemTimeChanged;
    }

    private void UpdateRows()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var row in _cities.Rows)
            row.Update(now);
    }

    // Also raised when the user's own time zone changes, for example while travelling.
    private void OnSystemTimeChanged(object? sender, EventArgs e)
    {
        TimeZoneInfo.ClearCachedData();
        Dispatcher.BeginInvoke(UpdateRows);
    }

    private void PlaceOnScreen()
    {
        var left = _settings.Left ?? SystemParameters.WorkArea.Right - ActualWidth - 20;
        var top = _settings.Top ?? SystemParameters.WorkArea.Top + 20;

        // Keeps the widget reachable after a monitor was disconnected.
        var minLeft = SystemParameters.VirtualScreenLeft;
        var minTop = SystemParameters.VirtualScreenTop;
        Left = Math.Max(minLeft, Math.Min(left, minLeft + SystemParameters.VirtualScreenWidth - ActualWidth));
        Top = Math.Max(minTop, Math.Min(top, minTop + SystemParameters.VirtualScreenHeight - ActualHeight));
    }

    /// <summary>Shows the widget again when it is hidden or behind other windows.</summary>
    public void BringForward()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        // Windows may refuse the activation; passing through topmost still raises the window.
        Topmost = true;
        Topmost = _settings.AlwaysOnTop;
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => Hide();

    private void OnNavBarDrag(object sender, MouseButtonEventArgs e)
    {
        DragMove();
        _settings.Left = Left;
        _settings.Top = Top;
        Save();
    }

    private void OnAddPopupOpened(object? sender, EventArgs e)
    {
        SearchBox.Clear();
        ShowLocations();
        // The box can take the focus only once the popup is on screen.
        Dispatcher.BeginInvoke(SearchBox.Focus, DispatcherPriority.Input);
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ShowLocations();

    private void ShowLocations()
    {
        var options = _cities.Options(SearchBox.Text);
        Locations.ItemsSource = options;
        Locations.Visibility = options.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoResults.Visibility = options.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        (Locations.Template.FindName("Scroller", Locations) as ScrollViewer)?.ScrollToTop();
    }

    // The tick itself is changed by the binding, which runs before this.
    private void OnLocationClick(object sender, RoutedEventArgs e) => Save();

    private void OnAddPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            AddPopup.IsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && SearchBox.Text.Trim().Length > 0
            && Locations.Items.Count > 0 && Locations.Items[0] is LocationOption first)
        {
            first.IsSelected = !first.IsSelected;
            Save();
            e.Handled = true;
        }
    }

    private void OnRemoveCityClick(object sender, RoutedEventArgs e)
    {
        _cities.Remove(((CityRow)((FrameworkElement)sender).DataContext).City);
        Save();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape && _reorder.Cancel())
            e.Handled = true;
    }

    private async void OnUpdateClick(object sender, RoutedEventArgs e) => await _updates.InstallAsync();

    private async void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        TopmostItem.IsChecked = Topmost;
        StartupItem.IsChecked = await StartupEntry.IsEnabledAsync();
    }

    private void OnTopmostClick(object sender, RoutedEventArgs e)
    {
        Topmost = _settings.AlwaysOnTop = TopmostItem.IsChecked;
        Save();
    }

    private async void OnStartupClick(object sender, RoutedEventArgs e) =>
        await StartupEntry.SetAsync(StartupItem.IsChecked);

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    private void Save()
    {
        _settings.CityIds = _cities.Rows.Select(r => r.City.Id).ToList();
        _settings.Save(Settings.DefaultPath);
    }
}
