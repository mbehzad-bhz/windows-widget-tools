using WorldClock;
using Xunit;

public class CityTests
{
    private static List<string> Search(string query) => City.Search(query).Select(c => c.Id).ToList();

    [Fact]
    public void The_whole_world_is_offered_once()
    {
        Assert.True(City.All.Select(c => c.CountryCode).Distinct().Count() > 240);
        Assert.Equal(City.All.Count, City.All.Select(c => c.Id).Distinct().Count());
        Assert.All(City.DefaultIds, id => Assert.NotNull(City.Find(id)));
    }

    [Theory]
    [InlineData("tehr", "IR/Tehran")]
    [InlineData("IRAN", "IR/Tehran")]
    [InlineData("sao paulo", "BR/São Paulo")]
    [InlineData("São", "BR/São Paulo")]
    [InlineData("angeles usa", "US/Los Angeles")]
    [InlineData("uk", "GB/London")]
    [InlineData("turkey", "TR/Istanbul")]
    [InlineData("ndjamena", "TD/N'Djamena")]
    [InlineData("port au", "HT/Port-au-Prince")]
    public void Search_finds_city_and_country_names(string query, string expected) =>
        Assert.Contains(expected, Search(query));

    [Fact]
    public void Search_matches_word_starts_only() => Assert.DoesNotContain("AL/Tirana", Search("iran"));

    [Fact]
    public void Matching_city_names_come_before_matching_countries() =>
        Assert.Equal("MX/Mexico City", Search("mexico")[0]);

    [Fact]
    public void Empty_search_gives_everything_and_nonsense_gives_nothing()
    {
        Assert.Equal(City.All.Count, Search("  ").Count);
        Assert.Empty(Search("qqqq"));
    }
}
