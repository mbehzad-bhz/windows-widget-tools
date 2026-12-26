using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorldClock;

public sealed class CityRow(City city) : INotifyPropertyChanged
{
    private ClockReading? _reading;
    private bool _isDragging;

    public event PropertyChangedEventHandler? PropertyChanged;

    public City City => city;
    public string Name => city.Name;

    public ClockReading? Reading
    {
        get => _reading;
        private set => Set(ref _reading, value);
    }

    public bool IsDragging
    {
        get => _isDragging;
        set => Set(ref _isDragging, value);
    }

    public void Update(DateTimeOffset now) => Reading = ClockReading.For(city, now, TimeZoneInfo.Local);

    private void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
