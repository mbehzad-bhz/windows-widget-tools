using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WorldClock;

/// <summary>
/// Reorders rows by dragging. The dragged row follows the pointer while the others slide aside;
/// the list itself changes only once the row has settled in its new place.
/// </summary>
internal sealed class RowReorder
{
    private static readonly Duration SlideTime = Time(180);
    private static readonly Duration SettleTime = Time(140);

    private readonly ItemsControl _list;
    private readonly CityList _cities;
    private readonly Action _reordered;

    private CityRow? _row;
    private int _from;
    private int _to;
    private double _pressedAt;
    private double _rowHeight;

    public RowReorder(ItemsControl list, CityList cities, Action reordered)
    {
        _list = list;
        _cities = cities;
        _reordered = reordered;

        list.MouseLeftButtonDown += (_, e) =>
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is CityRow row)
                Press(row, e.GetPosition(list).Y);
        };
        list.MouseMove += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragTo(e.GetPosition(list).Y);
        };
        list.MouseLeftButtonUp += (_, _) => list.ReleaseMouseCapture();
        list.LostMouseCapture += (_, _) => Drop();
    }

    public void Press(CityRow row, double y)
    {
        _row = row;
        _from = _to = _cities.Rows.IndexOf(row);
        _pressedAt = y;
        _rowHeight = _list.ActualHeight / _cities.Rows.Count;
        _list.CaptureMouse();
    }

    public void DragTo(double y)
    {
        if (_row is null)
            return;
        var distance = y - _pressedAt;
        if (!_row.IsDragging)
        {
            if (Math.Abs(distance) < SystemParameters.MinimumVerticalDragDistance)
                return;
            _row.IsDragging = true;
            _list.Cursor = Cursors.SizeNS;
            Panel.SetZIndex(Container(_from)!, 1);
            // Starts from here, so the row does not jump by the distance that began the drag.
            _pressedAt = y;
            distance = 0;
        }

        distance = Math.Clamp(distance, -_from * _rowHeight, (_cities.Rows.Count - 1 - _from) * _rowHeight);
        Shift(_from).Y = distance;
        MakeRoomAt(_from + (int)Math.Round(distance / _rowHeight));
    }

    /// <summary>Puts the dragged row back where it came from.</summary>
    public bool Cancel()
    {
        if (_row is not { IsDragging: true })
            return false;
        MakeRoomAt(_from);
        _list.ReleaseMouseCapture();
        return true;
    }

    private void Drop()
    {
        if (_row is not { IsDragging: true })
        {
            _row = null;
            return;
        }
        _list.Cursor = null;
        _list.IsHitTestVisible = false;
        Slide(_from, (_to - _from) * _rowHeight, SettleTime, Finish);
    }

    private void Finish()
    {
        // Resetting the offsets and moving the row happen in one frame, so nothing visibly jumps.
        for (var i = 0; i < _cities.Rows.Count; i++)
        {
            if (Container(i) is not { } container)
                continue;
            container.RenderTransform = Transform.Identity;
            Panel.SetZIndex(container, 0);
        }

        var row = _row!;
        _row = null;
        row.IsDragging = false;
        _list.IsHitTestVisible = true;
        if (_from == _to)
            return;
        _cities.Move(row, _to);
        _reordered();
    }

    private void MakeRoomAt(int index)
    {
        if (index == _to)
            return;
        for (var i = 0; i < _cities.Rows.Count; i++)
        {
            if (i != _from && OffsetFor(i, index) != OffsetFor(i, _to))
                Slide(i, OffsetFor(i, index), SlideTime);
        }
        _to = index;
    }

    private double OffsetFor(int i, int target) =>
        i > _from && i <= target ? -_rowHeight
        : i < _from && i >= target ? _rowHeight
        : 0;

    private void Slide(int index, double offset, Duration duration, Action? done = null)
    {
        var animation = new DoubleAnimation(offset, duration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        if (done is not null)
            animation.Completed += (_, _) => done();
        Shift(index).BeginAnimation(TranslateTransform.YProperty, animation);
    }

    private TranslateTransform Shift(int index)
    {
        var container = Container(index)!;
        if (container.RenderTransform is not TranslateTransform shift)
            container.RenderTransform = shift = new TranslateTransform();
        return shift;
    }

    private UIElement? Container(int index) =>
        _list.ItemContainerGenerator.ContainerFromIndex(index) as UIElement;

    // Follows the Windows setting that turns animations off.
    private static Duration Time(int milliseconds) =>
        TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? milliseconds : 0);
}
