using System.Globalization;
using WorldClock;
using Xunit;

public class ClockReadingTests
{
    private static ClockReading Read(string cityId, string utc) => ClockReading.For(
        City.All.Single(c => c.Id == cityId),
        DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture),
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));

    [Theory]
    [InlineData("tehran", "2026-01-15T12:00:00Z", "15:30", "2:30 hours ahead")]
    [InlineData("tehran", "2026-07-15T12:00:00Z", "15:30", "1:30 hours ahead")]
    [InlineData("toronto", "2026-01-15T12:00:00Z", "07:00", "6 hours behind")]
    // Canada changes its clocks three weeks before Germany does.
    [InlineData("toronto", "2026-03-15T12:00:00Z", "08:00", "5 hours behind")]
    [InlineData("los-angeles", "2026-07-15T12:00:00Z", "05:00", "9 hours behind")]
    [InlineData("london", "2026-07-15T12:00:00Z", "13:00", "1 hour behind")]
    [InlineData("berlin", "2026-07-15T12:00:00Z", "14:00", "Same time as you")]
    public void Time_and_difference_follow_daylight_saving(string city, string utc, string time, string difference)
    {
        var reading = Read(city, utc);
        Assert.Equal(time, reading.Time);
        Assert.Equal(difference, reading.Difference);
    }

    [Theory]
    [InlineData("tehran", "2026-12-26T19:00:00Z", "Today, Saturday 26 December")]
    [InlineData("tehran", "2026-12-26T21:00:00Z", "Tomorrow, Sunday 27 December")]
    [InlineData("toronto", "2026-12-27T00:00:00Z", "Yesterday, Saturday 26 December")]
    public void Date_uses_the_citys_own_day(string city, string utc, string date) =>
        Assert.Equal(date, Read(city, utc).Date);

    [Theory]
    [InlineData("fa-IR")]
    [InlineData("de-DE")]
    public void Text_stays_English_whatever_the_system_language(string culture)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var reading = Read("tehran", "2026-12-26T19:00:00Z");
            Assert.Equal(("22:30", "Today, Saturday 26 December", "2:30 hours ahead"),
                (reading.Time, reading.Date, reading.Difference));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Every_offered_city_has_a_known_time_zone() =>
        Assert.All(City.All, c => TimeZoneInfo.FindSystemTimeZoneById(c.TimeZoneId));
}
