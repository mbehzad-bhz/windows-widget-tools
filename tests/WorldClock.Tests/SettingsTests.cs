using System.IO;
using WorldClock;
using Xunit;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    [Fact]
    public void Saved_settings_are_restored()
    {
        new Settings { CityIds = ["JP/Tokyo", "IR/Tehran"], AlwaysOnTop = true, Left = 12, Top = 34 }.Save(FilePath);
        var loaded = Settings.Load(FilePath);
        Assert.Equal(["JP/Tokyo", "IR/Tehran"], loaded.CityIds);
        Assert.True(loaded.AlwaysOnTop);
        Assert.Equal((12d, 34d), (loaded.Left, loaded.Top));
    }

    [Fact]
    public void Widget_is_not_on_top_unless_chosen_even_after_an_earlier_version()
    {
        Assert.False(Settings.Load(FilePath).AlwaysOnTop);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, """{"AlwaysOnTop":true}""");
        Assert.False(Settings.Load(FilePath).AlwaysOnTop);
    }

    [Fact]
    public void Cities_saved_by_the_first_version_are_kept_in_order()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, """{"CityIds":["los-angeles","berlin","sydney"]}""");
        Assert.Equal(["US/Los Angeles", "DE/Berlin", "AU/Sydney"], Settings.Load(FilePath).CityIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("""{"CityIds":null}""")]
    [InlineData("""{"CityIds":["atlantis"]}""")]
    public void Missing_or_damaged_settings_give_the_default_cities(string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(FilePath, content);
        }
        Assert.Equal(City.DefaultIds, Settings.Load(FilePath).CityIds);
    }
}
