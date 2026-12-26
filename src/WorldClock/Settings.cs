using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldClock;

public sealed class Settings
{
    public List<string> CityIds { get; set; } = [.. City.DefaultIds];

    // Stored under a new name: earlier versions saved "AlwaysOnTop": true without the user choosing it.
    [JsonPropertyName("KeepOnTop")]
    public bool AlwaysOnTop { get; set; }

    public double? Left { get; set; }
    public double? Top { get; set; }

    // The first version offered twelve cities under these names.
    private static readonly Dictionary<string, string> FirstVersionIds = new()
    {
        ["berlin"] = "DE/Berlin",
        ["tehran"] = "IR/Tehran",
        ["toronto"] = "CA/Toronto",
        ["new-york"] = "US/New York",
        ["chicago"] = "US/Chicago",
        ["denver"] = "US/Denver",
        ["los-angeles"] = "US/Los Angeles",
        ["london"] = "GB/London",
        ["istanbul"] = "TR/Istanbul",
        ["dubai"] = "AE/Dubai",
        ["tokyo"] = "JP/Tokyo",
        ["sydney"] = "AU/Sydney",
    };

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WorldClock", "settings.json");

    /// <summary>Loads settings; a missing or damaged file gives the defaults.</summary>
    public static Settings Load(string path)
    {
        Settings? settings = null;
        try
        {
            if (File.Exists(path))
                settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
        }

        settings ??= new Settings();
        settings.CityIds = (settings.CityIds ?? [])
            .Select(id => FirstVersionIds.GetValueOrDefault(id, id))
            .Where(id => City.Find(id) is not null).Distinct().ToList();
        if (settings.CityIds.Count == 0)
            settings.CityIds = [.. City.DefaultIds];
        return settings;
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The clock stays usable when its preferences cannot be stored.
        }
    }
}
