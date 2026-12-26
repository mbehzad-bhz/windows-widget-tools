using System.Collections.ObjectModel;

namespace WorldClock;

/// <summary>The cities on the widget, in display order.</summary>
public sealed class CityList(IEnumerable<string> cityIds)
{
    public ObservableCollection<CityRow> Rows { get; } =
        new(cityIds.Select(City.Find).OfType<City>().Select(c => new CityRow(c)));

    public bool Contains(City city) => Rows.Any(r => r.City == city);

    public void Add(City city)
    {
        if (Contains(city))
            return;
        var row = new CityRow(city);
        row.Update(DateTimeOffset.UtcNow);
        Rows.Add(row);
    }

    /// <summary>Removes a city. The last one stays, because an empty widget is of no use.</summary>
    public void Remove(City city)
    {
        if (Rows.Count > 1 && Rows.FirstOrDefault(r => r.City == city) is { } row)
            Rows.Remove(row);
    }

    public void Move(CityRow row, int index)
    {
        var from = Rows.IndexOf(row);
        var to = Math.Clamp(index, 0, Rows.Count - 1);
        if (from >= 0 && from != to)
            Rows.Move(from, to);
    }

    /// <summary>The choices for a search. Without a query, the cities already shown come first.</summary>
    public IReadOnlyList<LocationOption> Options(string query)
    {
        IEnumerable<City> cities = City.Search(query);
        if (string.IsNullOrWhiteSpace(query))
            cities = cities.OrderBy(c => Contains(c) ? 0 : 1);
        return cities.Select(c => new LocationOption(c, this)).ToList();
    }
}
