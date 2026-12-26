using System.Collections.ObjectModel;

namespace WorldClock;

/// <summary>The cities on the widget, in display order, and those that can still be added.</summary>
public sealed class CityList
{
    public CityList(IEnumerable<string> cityIds)
    {
        Rows = new(cityIds.Select(id => new CityRow(City.All.First(c => c.Id == id))));
        Available = new(City.All.Except(Rows.Select(r => r.City)).OrderBy(c => c.Name, StringComparer.Ordinal));
    }

    public ObservableCollection<CityRow> Rows { get; }
    public ObservableCollection<City> Available { get; }

    public void Add(City city)
    {
        if (!Available.Remove(city))
            return;
        var row = new CityRow(city);
        row.Update(DateTimeOffset.UtcNow);
        Rows.Add(row);
    }

    /// <summary>Removes a row. The last one stays, because an empty widget is of no use.</summary>
    public void Remove(CityRow row)
    {
        if (Rows.Count == 1 || !Rows.Remove(row))
            return;
        var index = Available.TakeWhile(c => string.CompareOrdinal(c.Name, row.Name) < 0).Count();
        Available.Insert(index, row.City);
    }

    public void Move(CityRow row, int index)
    {
        var from = Rows.IndexOf(row);
        var to = Math.Clamp(index, 0, Rows.Count - 1);
        if (from >= 0 && from != to)
            Rows.Move(from, to);
    }
}
