using WorldClock;
using Xunit;

public class CityListTests
{
    private static readonly City Tokyo = City.Find("JP/Tokyo")!;

    private static string Shown(CityList list) => string.Join(",", list.Rows.Select(r => r.City.Name));

    [Fact]
    public void Added_city_goes_last_with_its_time_and_cannot_be_added_twice()
    {
        var list = new CityList(["DE/Berlin"]);
        list.Add(Tokyo);
        list.Add(Tokyo);
        Assert.Equal("Berlin,Tokyo", Shown(list));
        Assert.NotNull(list.Rows[1].Reading);
    }

    [Fact]
    public void Cities_can_be_removed_except_the_last()
    {
        var list = new CityList(["DE/Berlin", "JP/Tokyo"]);
        list.Remove(City.Find("DE/Berlin")!);
        Assert.Equal("Tokyo", Shown(list));
        list.Remove(Tokyo);
        Assert.Equal("Tokyo", Shown(list));
    }

    [Theory]
    [InlineData(0, 2, "Tehran,Toronto,Berlin")]
    [InlineData(2, 0, "Toronto,Berlin,Tehran")]
    [InlineData(1, 1, "Berlin,Tehran,Toronto")]
    [InlineData(0, 99, "Tehran,Toronto,Berlin")]
    [InlineData(2, -5, "Toronto,Berlin,Tehran")]
    public void Moving_reorders_and_stays_inside_the_list(int from, int to, string expected)
    {
        var list = new CityList(["DE/Berlin", "IR/Tehran", "CA/Toronto"]);
        list.Move(list.Rows[from], to);
        Assert.Equal(expected, Shown(list));
    }

    [Fact]
    public void Options_are_ticked_only_for_cities_on_the_widget()
    {
        var list = new CityList(["JP/Tokyo", "DE/Berlin"]);
        var options = list.Options("");
        Assert.Equal(City.All.Count, options.Count);
        Assert.Equal(["Berlin", "Tokyo"], options.Where(o => o.IsSelected).Select(o => o.City.Name));
        Assert.True(options[0].IsSelected && options[1].IsSelected && !options[2].IsSelected);
    }

    [Fact]
    public void Ticking_adds_and_unticking_removes_but_the_last_tick_stays()
    {
        var list = new CityList(["DE/Berlin"]);
        var tokyo = list.Options("tokyo").Single();
        tokyo.IsSelected = true;
        Assert.Equal("Berlin,Tokyo", Shown(list));
        tokyo.IsSelected = false;
        Assert.Equal("Berlin", Shown(list));
        var berlin = list.Options("berlin").Single();
        berlin.IsSelected = false;
        Assert.True(berlin.IsSelected);
    }
}
