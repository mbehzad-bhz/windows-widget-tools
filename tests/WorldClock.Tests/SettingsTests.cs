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
        new Settings { CityIds = ["tokyo", "tehran"], AlwaysOnTop = false, Left = 12, Top = 34 }.Save(FilePath);
        var loaded = Settings.Load(FilePath);
        Assert.Equal(["tokyo", "tehran"], loaded.CityIds);
        Assert.False(loaded.AlwaysOnTop);
        Assert.Equal((12d, 34d), (loaded.Left, loaded.Top));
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
