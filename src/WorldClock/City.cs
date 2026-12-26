using System.Globalization;
using System.IO;
using System.Text;

namespace WorldClock;

public sealed record City(string CountryCode, string Country, string Name, string TimeZoneId)
{
    private string[] _searchWords = [];

    public string Id => $"{CountryCode}/{Name}";

    /// <summary>Every location the widget offers, in alphabetical order.</summary>
    public static IReadOnlyList<City> All { get; } = Load();

    public static IReadOnlyList<string> DefaultIds { get; } =
        ["DE/Berlin", "IR/Tehran", "CA/Toronto", "US/New York", "US/Los Angeles"];

    public static City? Find(string id) => All.FirstOrDefault(c => c.Id == id);

    /// <summary>
    /// Finds locations where every word of the query starts a word of the city, country or country code.
    /// Accents and case do not matter. Cities whose own name matches come first.
    /// </summary>
    public static IReadOnlyList<City> Search(string query)
    {
        var words = Words(query);
        return All
            .Where(c => words.All(w => c._searchWords.Any(s => s.StartsWith(w, StringComparison.Ordinal))))
            .OrderBy(c => words.Length > 0 && Words(c.Name)[0].StartsWith(words[0], StringComparison.Ordinal) ? 0 : 1)
            .ToList();
    }

    private static List<City> Load()
    {
        using var reader = new StreamReader(
            typeof(City).Assembly.GetManifestResourceStream("Locations.tsv")!, Encoding.UTF8);
        var cities = new List<City>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#')
                continue;
            var fields = line.Split('\t');
            cities.Add(new City(fields[0], fields[1], fields[2], fields[3])
            {
                _searchWords = Words(string.Join(' ', fields.Where((_, i) => i != 3))),
            });
        }
        return cities.OrderBy(c => string.Join(' ', Words(c.Name)), StringComparer.Ordinal).ToList();
    }

    private static string[] Words(string text)
    {
        var plain = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c))
                plain.Append(char.ToLowerInvariant(c));
            else if (c != '\'' && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                plain.Append(' ');
        }
        return plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
