using System.ComponentModel;

namespace WorldClock;

/// <summary>One line of the location list; ticking it puts the city on the widget.</summary>
public sealed class LocationOption(City city, CityList list) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public City City => city;

    public bool IsSelected
    {
        get => list.Contains(city);
        set
        {
            if (value)
                list.Add(city);
            else
                list.Remove(city);
            // Also restores the tick when the last city could not be removed.
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}
