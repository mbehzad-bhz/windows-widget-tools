using System.Globalization;

namespace WorldClock;

/// <summary>What one city's row shows at a given instant.</summary>
public sealed record ClockReading(string Time, string Date, string Difference, bool IsDaytime)
{
    public static ClockReading For(City city, DateTimeOffset now, TimeZoneInfo localZone)
    {
        var there = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(city.TimeZoneId));
        var here = TimeZoneInfo.ConvertTime(now, localZone);

        // The invariant culture keeps the text English whatever language Windows uses.
        return new ClockReading(
            there.ToString("HH:mm", CultureInfo.InvariantCulture),
            $"{DayRelation((there.Date - here.Date).Days)}, {there.ToString("dddd d MMMM", CultureInfo.InvariantCulture)}",
            FormatDifference(there.Offset - here.Offset),
            there.Hour is >= 6 and < 18);
    }

    private static string DayRelation(int days) => days switch
    {
        0 => "Today",
        > 0 => "Tomorrow",
        < 0 => "Yesterday",
    };

    private static string FormatDifference(TimeSpan difference)
    {
        if (difference == TimeSpan.Zero)
            return "Same time as you";

        var size = difference.Duration();
        var hours = (int)size.TotalHours;
        var amount = size.Minutes == 0 ? $"{hours}" : $"{hours}:{size.Minutes:00}";
        var unit = size == TimeSpan.FromHours(1) ? "hour" : "hours";
        return $"{amount} {unit} {(difference > TimeSpan.Zero ? "ahead" : "behind")}";
    }
}
