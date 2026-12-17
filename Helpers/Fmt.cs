using System.Globalization;

namespace Ketemu.Helpers;

/// <summary>Dates and relative times for the views. The site works in WIB (UTC+7, no daylight saving).</summary>
public static class Fmt
{
    // Invariant culture uses English month and day names, and works without ICU in the container.
    private static readonly CultureInfo En = CultureInfo.InvariantCulture;

    public static DateTime NowWib => DateTime.UtcNow.AddHours(7);

    public static DateOnly TodayWib => DateOnly.FromDateTime(NowWib);

    public static string DayMonth(DateOnly d) => d.ToString("d MMM", En);

    public static string Date(DateOnly d) => d.ToString("d MMM yyyy", En);

    public static string LongDate(DateOnly d) => d.ToString("dddd d MMMM yyyy", En);

    public static string Ago(DateTime t)
    {
        var d = NowWib - t;
        if (d.TotalMinutes < 1) return "just now";
        if (d.TotalMinutes < 60) return Plural((int)d.TotalMinutes, "minute") + " ago";
        if (d.TotalHours < 24) return Plural((int)d.TotalHours, "hour") + " ago";
        var days = (int)d.TotalDays;
        if (days == 1) return "yesterday";
        if (days < 7) return days + " days ago";
        return t.ToString(t.Year == NowWib.Year ? "d MMM" : "d MMM yyyy", En);
    }

    public static string Plural(long n, string word) => n == 1 ? $"1 {word}" : $"{n} {word}s";
}
