using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WorldClock;

public partial class MainWindow : Window
{
    private readonly Settings _settings = Settings.Load(Settings.DefaultPath);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CityList _cities;
    private CityRow? _pressedRow;
    private double _pressedAt;

    public MainWindow()
    {
        _cities = new CityList(_settings.CityIds);
        UpdateRows();
        DataContext = _cities;
        InitializeComponent();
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

    private void OnNavBarDrag(object sender, MouseButtonEventArgs e)
    {
        DragMove();
        _settings.Left = Left;
        _settings.Top = Top;
        Save();
    }

    private void OnAddCityClick(object sender, RoutedEventArgs e)
    {
        AddPopup.IsOpen = false;
        _cities.Add((City)((FrameworkElement)sender).DataContext);
        Save();
    }

    private void OnRemoveCityClick(object sender, RoutedEventArgs e)
    {
        _cities.Remove((CityRow)((FrameworkElement)sender).DataContext);
        Save();
    }

    private void OnRowPressed(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not CityRow row)
            return;
        _pressedRow = row;
        _pressedAt = e.GetPosition(Rows).Y;
        // The list holds the capture, because a row's visual is recreated when it moves.
        Rows.CaptureMouse();
    }

    private void OnRowDragged(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragRowTo(e.GetPosition(Rows).Y);
    }

    private void DragRowTo(double y)
    {
        if (_pressedRow is null)
            return;
        if (!_pressedRow.IsDragging && Math.Abs(y - _pressedAt) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _pressedRow.IsDragging = true;
        Rows.Cursor = Cursors.SizeNS;
        var rowHeight = Rows.ActualHeight / _cities.Rows.Count;
        _cities.Move(_pressedRow, (int)Math.Floor(y / rowHeight));
    }

    private void OnRowReleased(object sender, MouseButtonEventArgs e) => Rows.ReleaseMouseCapture();

    private void OnRowDragEnded(object sender, MouseEventArgs e)
    {
        if (_pressedRow is null)
            return;
        var moved = _pressedRow.IsDragging;
        _pressedRow.IsDragging = false;
        _pressedRow = null;
        Rows.Cursor = null;
        if (moved)
            Save();
    }

    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        TopmostItem.IsChecked = Topmost;
        StartupItem.IsChecked = StartupEntry.IsEnabled;
    }

    private void OnTopmostClick(object sender, RoutedEventArgs e)
    {
        Topmost = _settings.AlwaysOnTop = TopmostItem.IsChecked;
        Save();
    }

    private void OnStartupClick(object sender, RoutedEventArgs e) => StartupEntry.Set(StartupItem.IsChecked);

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    private void Save()
    {
        _settings.CityIds = _cities.Rows.Select(r => r.City.Id).ToList();
        _settings.Save(Settings.DefaultPath);
    }
}
