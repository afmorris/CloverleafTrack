using System.Globalization;
using System.Text.RegularExpressions;

namespace CloverleafTrack.Services;

/// <summary>
/// Races measured in yards, run in Ohio until about 1980. Each is an event of its own: the time is kept as it was printed, never ranked
/// with the metric race, and never a school record. A yard race is known by its name, and Events.IsLegacy in the database uses the
/// same rule (docs/migration_yard_events.sql).
/// </summary>
public static partial class YardRaces
{
    private const double MetersPerYard = 0.9144;
    private const double Mile = 1609.344;

    /// <summary>100M is 9% longer, too far apart for an "about" time. The two pages still link to each other.</summary>
    private const string NotConverted = "100 Yards";

    /// <summary>The race that replaced each yard race.</summary>
    private static readonly Dictionary<string, (string Metric, double Meters, double YardMeters)> Replacements = new(StringComparer.OrdinalIgnoreCase)
    {
        [NotConverted] = ("100M", 100, 100 * MetersPerYard),
        ["220 Yards"] = ("200M", 200, 220 * MetersPerYard),
        ["440 Yards"] = ("400M", 400, 440 * MetersPerYard),
        ["880 Yards"] = ("800M", 800, 880 * MetersPerYard),
        ["Mile"] = ("1600M", 1600, Mile),
        ["Two Mile"] = ("3200M", 3200, 2 * Mile),
        ["120 Yard High Hurdles"] = ("110M Hurdles", 110, 120 * MetersPerYard),
        ["330 Yard Hurdles"] = ("300M Hurdles", 300, 330 * MetersPerYard),
        ["4x110 Yard Relay"] = ("4x100M Relay", 400, 440 * MetersPerYard),
        ["4x220 Yard Relay"] = ("4x200M Relay", 800, 880 * MetersPerYard),
        ["4x440 Yard Relay"] = ("4x400M Relay", 1600, Mile),
        ["4x880 Yard Relay"] = ("4x800M Relay", 3200, 2 * Mile)
    };

    public static bool IsYardRace(string eventName) => YardName().IsMatch(eventName);

    /// <summary>"400M" for 440 yards. Null when nothing close replaced it.</summary>
    public static string? Metric(string eventName) => Replacements.TryGetValue(eventName, out var r) ? r.Metric : null;

    /// <summary>The yard race a metric one replaced: "440 Yards" for 400M.</summary>
    public static string? YardsFor(string metricName) =>
        Replacements.Where(r => r.Value.Metric.Equals(metricName, StringComparison.OrdinalIgnoreCase)).Select(r => r.Key).FirstOrDefault();

    /// <summary>"about 53.8 for 400M": the same pace over the metric distance. One decimal, because the watches were read to a tenth.</summary>
    public static string? About(string eventName, double? seconds)
    {
        if (seconds is not { } time || eventName.Equals(NotConverted, StringComparison.OrdinalIgnoreCase) || !Replacements.TryGetValue(eventName, out var r)) return null;
        return $"about {Tenths(time * r.Meters / r.YardMeters)} for {PageText.LowerFirst(PageText.EventLabel(r.Metric, Models.Enums.Environment.Outdoor))}";
    }

    /// <summary>"This race is 2.3 meters longer than the 400M, which replaced it around 1980."</summary>
    public static string Explanation(string eventName)
    {
        if (!Replacements.TryGetValue(eventName, out var r)) return "Races in yards ended around 1980.";
        var gap = r.YardMeters - r.Meters;
        return string.Create(CultureInfo.InvariantCulture,
            $"This race is {Math.Abs(gap):0.0} meters {(gap > 0 ? "longer" : "shorter")} than the {PageText.LowerFirst(PageText.EventLabel(r.Metric, Models.Enums.Environment.Outdoor))}, which replaced it around 1980.");
    }

    /// <summary>A yard race timed to a tenth keeps one decimal ("54.1"), as it was printed. Everything else has two.</summary>
    public static string Time(string eventName, double seconds) =>
        IsYardRace(eventName) && Math.Abs(seconds * 10 - Math.Round(seconds * 10)) < 0.001 ? Tenths(seconds) : PageText.Time(seconds);

    private static string Tenths(double seconds)
    {
        seconds = Math.Round(seconds, 1, MidpointRounding.AwayFromZero);
        return seconds >= 60
            ? string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 60)}:{seconds % 60:00.0}")
            : string.Create(CultureInfo.InvariantCulture, $"{seconds:0.0}");
    }

    [GeneratedRegex(@"\bYards?\b|\bMile\b", RegexOptions.IgnoreCase)]
    private static partial Regex YardName();
}
