using WorldClock;
using Xunit;

public class CityListTests
{
    private static string Shown(CityList list) => string.Join(",", list.Rows.Select(r => r.City.Id));

    [Fact]
    public void Only_cities_not_shown_are_available_in_alphabetical_order()
    {
        var list = new CityList(["berlin", "tehran"]);
        Assert.Equal(City.All.Count - 2, list.Available.Count);
        Assert.DoesNotContain(list.Available, c => c.Id is "berlin" or "tehran");
        Assert.Equal(list.Available.OrderBy(c => c.Name, StringComparer.Ordinal), list.Available);
    }

    [Fact]
    public void Added_city_goes_last_with_its_time_and_cannot_be_added_twice()
    {
        var list = new CityList(["berlin"]);
        var tokyo = City.All.Single(c => c.Id == "tokyo");
        list.Add(tokyo);
        list.Add(tokyo);
        Assert.Equal("berlin,tokyo", Shown(list));
        Assert.NotNull(list.Rows[1].Reading);
        Assert.DoesNotContain(tokyo, list.Available);
    }

    [Fact]
    public void Removed_city_becomes_available_again_in_its_place()
    {
        var list = new CityList(["berlin", "tehran"]);
        list.Remove(list.Rows[0]);
        Assert.Equal("tehran", Shown(list));
        Assert.Equal(list.Available.OrderBy(c => c.Name, StringComparer.Ordinal), list.Available);
        Assert.Contains(list.Available, c => c.Id == "berlin");
    }

    [Fact]
    public void Last_city_cannot_be_removed()
    {
        var list = new CityList(["berlin"]);
        list.Remove(list.Rows[0]);
        Assert.Equal("berlin", Shown(list));
    }

    [Theory]
    [InlineData(0, 2, "tehran,toronto,berlin")]
    [InlineData(2, 0, "toronto,berlin,tehran")]
    [InlineData(1, 1, "berlin,tehran,toronto")]
    [InlineData(0, 99, "tehran,toronto,berlin")]
    [InlineData(2, -5, "toronto,berlin,tehran")]
    public void Moving_reorders_and_stays_inside_the_list(int from, int to, string expected)
    {
        var list = new CityList(["berlin", "tehran", "toronto"]);
        list.Move(list.Rows[from], to);
        Assert.Equal(expected, Shown(list));
    }
}
