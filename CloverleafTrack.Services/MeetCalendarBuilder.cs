using System.Globalization;
using System.Text;
using CloverleafTrack.Models;

namespace CloverleafTrack.Services;

/// <summary>
/// The meet schedule as an iCalendar file (RFC 5545) people import once. It is a snapshot, not a subscription: nothing in it asks a
/// calendar app to refresh. Each meet is an all-day event, as Tony chose: many have no start time on file.
/// </summary>
public static class MeetCalendarBuilder
{
    private const int MaxLineBytes = 75;

    /// <summary>Meets today or later, soonest first. By date, because a new season's meets are entered before it is made current.</summary>
    public static List<Meet> Upcoming(IEnumerable<Meet> meets, DateTime today) =>
        meets.Where(m => m.Date.Date >= today.Date).OrderBy(m => m.Date).ThenBy(m => m.Name).ToList();

    public static string Build(IEnumerable<Meet> meets, DateTime createdUtc, Func<Meet, string> pageUrl)
    {
        var file = new StringBuilder();
        void Line(string text) => file.Append(Fold(text)).Append("\r\n");

        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Cloverleaf Track//Meet schedule//EN");
        Line("CALSCALE:GREGORIAN");
        Line("METHOD:PUBLISH");
        foreach (var meet in meets)
        {
            Line("BEGIN:VEVENT");
            // The same meet keeps its id, so importing a newer file updates it in most apps instead of adding it twice.
            Line($"UID:meet-{meet.Id}@cloverleaftrack.com");
            Line($"DTSTAMP:{createdUtc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)}");
            Line($"DTSTART;VALUE=DATE:{Day(meet.Date)}");
            Line($"DTEND;VALUE=DATE:{Day(meet.Date.AddDays(1))}");
            Line($"SUMMARY:{Escape("Track: " + PageText.MeetLabel(meet.Name))}");
            if (Place(meet.Location) is { Length: > 0 } place) Line($"LOCATION:{Escape(place)}");
            Line($"URL:{pageUrl(meet)}");
            Line("TRANSP:TRANSPARENT");
            Line("END:VEVENT");
        }

        Line("END:VCALENDAR");
        return file.ToString();
    }

    private static string Day(DateTime date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string Place(Location? location)
    {
        if (location is null || !MeetsPageBuilder.IsKnownPlace(location.Name)) return string.Empty;
        var state = $"{location.State} {location.ZipCode}".Trim();
        return string.Join(", ", new[] { location.Name, location.City, state }.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    private static string Escape(string text) =>
        text.Replace("\\", @"\\").Replace(";", @"\;").Replace(",", @"\,").Replace("\r\n", @"\n").Replace("\n", @"\n");

    /// <summary>Lines may hold 75 bytes; the rest continues on lines that start with a space. Never splits a character.</summary>
    private static string Fold(string line)
    {
        if (Encoding.UTF8.GetByteCount(line) <= MaxLineBytes) return line;
        var folded = new StringBuilder();
        var bytes = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            if (bytes + rune.Utf8SequenceLength > MaxLineBytes)
            {
                folded.Append("\r\n ");
                bytes = 1;
            }

            folded.Append(rune.ToString());
            bytes += rune.Utf8SequenceLength;
        }

        return folded.ToString();
    }
}
