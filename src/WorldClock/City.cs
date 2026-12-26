namespace WorldClock;

public sealed record City(string Id, string Name, string TimeZoneId)
{
    public static IReadOnlyList<City> All { get; } =
    [
        new("berlin", "Germany", "Europe/Berlin"),
        new("tehran", "Tehran", "Asia/Tehran"),
        new("toronto", "Toronto", "America/Toronto"),
        new("new-york", "New York", "America/New_York"),
        new("chicago", "Chicago", "America/Chicago"),
        new("denver", "Denver", "America/Denver"),
        new("los-angeles", "Los Angeles", "America/Los_Angeles"),
        new("london", "London", "Europe/London"),
        new("istanbul", "Istanbul", "Europe/Istanbul"),
        new("dubai", "Dubai", "Asia/Dubai"),
        new("tokyo", "Tokyo", "Asia/Tokyo"),
        new("sydney", "Sydney", "Australia/Sydney"),
    ];

    public static IReadOnlyList<string> DefaultIds { get; } =
        ["berlin", "tehran", "toronto", "new-york", "los-angeles"];
}
