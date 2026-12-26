using System.IO;
using System.Text.Json;

namespace WorldClock;

public sealed class Settings
{
    public List<string> CityIds { get; set; } = [.. City.DefaultIds];
    public bool AlwaysOnTop { get; set; } = true;
    public double? Left { get; set; }
    public double? Top { get; set; }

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
            .Where(id => City.All.Any(c => c.Id == id)).Distinct().ToList();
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
