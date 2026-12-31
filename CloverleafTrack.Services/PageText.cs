using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>How the redesigned pages write events, marks, meets, dates and names.</summary>
public static partial class PageText
{
    /// <summary>"4x200M Relay" indoors to "Indoor 4x200M relay", or "4x200M relay, indoor" with <paramref name="suffix"/>.</summary>
    internal static string EventLabel(string name, Environment environment, bool suffix = false)
    {
        var lowered = CapitalisedWord().Replace(name.Trim(), m => m.Value.ToLowerInvariant());
        if (lowered.EndsWith("medley", StringComparison.Ordinal)) lowered += " relay";
        var sentence = UpperFirst(lowered);
        if (environment != Environment.Indoor) return sentence;
        return suffix ? $"{sentence}, indoor" : $"Indoor {LowerFirst(sentence)}";
    }

    /// <summary>Always lowercase: the static export saves a page under the address it was linked by, and the live site is case-sensitive.</summary>
    internal static string EventHref(string eventKey) => $"/events/{eventKey.ToLowerInvariant()}";

    /// <summary>The page always shows the date, so the year in front of a meet's name says nothing. Links still use the full name.</summary>
    internal static string MeetLabel(string name) => LeadingYear().Replace(name, "");

    /// <summary>The first day of a two-day meet, on the schedule as "… Day 1". The results, and the count, go with the last day.</summary>
    internal static bool IsFirstDay(string meetName) => meetName.EndsWith(" Day 1", StringComparison.Ordinal);

    /// <summary>Shorter still, for a list where the season and its other meets are in view: "State Championships", "Division III District".</summary>
    internal static string ShortMeetLabel(string name)
    {
        var label = MeetLabel(name).Trim();
        if (IsFirstDay(label)) return $"{ShortMeetLabel(label[..^6])}, day 1";
        if (StateMeet().IsMatch(label)) return label.Contains("Seated", StringComparison.OrdinalIgnoreCase) ? "State Championships, seated division" : "State Championships";
        return label.Replace("District Track Meet", "District").Replace("Regional Track Meet", "Regional").Replace(" Athletic Conference ", " Conference ");
    }

    /// <summary>"2025-2026" to "2025–26".</summary>
    public static string SeasonLabel(string name) =>
        name.Length == 9 && name[4] == '-' ? $"{name[..4]}–{name[7..]}" : name;

    /// <summary>Said beside the place, when a source gives the place and no mark.</summary>
    internal static string NotOnFile(string eventName, bool isField) =>
        !isField ? "Time not on file"
        : eventName.Contains("high jump", StringComparison.OrdinalIgnoreCase) || eventName.Contains("vault", StringComparison.OrdinalIgnoreCase) ? "Height not on file" : "Distance not on file";

    internal static string Count(int n, string noun) => $"{n.ToString("N0", CultureInfo.InvariantCulture)} {noun}{(n == 1 ? "" : "s")}";

    internal static string JoinNames(IReadOnlyList<string> names) =>
        names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";

    /// <summary>Every length on the site, a mark or a gain: feet, a dash, then inches with two digits and two decimals. "18-03.50", "0-10.50".</summary>
    public static string Distance(double inches)
    {
        inches = Math.Round(inches, 2, MidpointRounding.AwayFromZero);
        var feet = Math.Floor(inches / 12);
        return string.Create(CultureInfo.InvariantCulture, $"{feet:0}-{inches - feet * 12:00.00}");
    }

    /// <summary>Recaps written before the site used <see cref="Distance"/> say 18' 3.5". They are shown the new way; the stored text isn't changed.</summary>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? StandardDistances(string? text) => text == null ? null : FeetAndInches().Replace(text, m =>
        Distance(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 12 + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)));

    internal static string Time(double seconds) => seconds >= 60
        ? string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 60)}:{seconds % 60:00.00}")
        : string.Create(CultureInfo.InvariantCulture, $"{seconds:0.00}");

    internal static string Ordinal(int n) => n + (n % 100 is >= 11 and <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    internal static string UpperFirst(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    internal static string LowerFirst(string s) => s.Length > 1 && char.IsLower(s[1]) && !s.StartsWith("Swedish", StringComparison.Ordinal) ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    [GeneratedRegex("""(\d+)['′’] ?(\d+(?:\.\d+)?)["″”]""")]
    private static partial Regex FeetAndInches();

    [GeneratedRegex(@"^(19|20)\d\d\s+")]
    private static partial Regex LeadingYear();

    [GeneratedRegex(@"^OHSAA\b.*\bState\b.*\bChampionships?$", RegexOptions.IgnoreCase)]
    private static partial Regex StateMeet();

    [GeneratedRegex("(?!Swedish)[A-Z](?=[a-z])")]
    private static partial Regex CapitalisedWord();

    /// <summary>Last names, with an initial when two people in the list share one.</summary>
    internal static List<string> LastNames(IReadOnlyList<string> fullNames)
    {
        static string Last(string name) => name.Contains(' ') ? name[(name.IndexOf(' ') + 1)..] : name;
        return fullNames
            .Select(m => fullNames.Count(o => Last(o).Equals(Last(m), StringComparison.OrdinalIgnoreCase)) > 1 ? $"{m[0]}. {Last(m)}" : Last(m))
            .ToList();
    }

    /// <summary>Old marks whose meet was never found sit in a "1986 Unknown Meet" with a made-up date: only the year is real.</summary>
    internal static bool IsUnknownMeet(string meetName) => MeetLabel(meetName).StartsWith("Unknown", StringComparison.OrdinalIgnoreCase);

    internal static string DateLabel(DateTime date, string meetName) =>
        date.ToString(IsUnknownMeet(meetName) ? "yyyy" : "MMMM d, yyyy", CultureInfo.InvariantCulture);

    internal static string ShortDateLabel(DateTime date, string meetName) =>
        date.ToString(IsUnknownMeet(meetName) ? "yyyy" : "MMM d, yyyy", CultureInfo.InvariantCulture);

    /// <summary>"May 23, 2026, Division III District Track Meet", or just "1986".</summary>
    internal static string DateAndMeet(DateTime date, string meetName) =>
        DateLabel(date, meetName) + (IsUnknownMeet(meetName) ? "" : $", {MeetLabel(meetName)}");

    internal static string PlaceWord(int place) => place switch
    {
        1 => "first", 2 => "second", 3 => "third", 4 => "fourth", 5 => "fifth", 6 => "sixth", 7 => "seventh", 8 => "eighth", 9 => "ninth", 10 => "tenth",
        _ => Ordinal(place)
    };

    /// <summary>"Girls indoor high jump".</summary>
    internal static string TeamEventLabel(Gender gender, string name, Environment environment)
    {
        // Some mixed relays already have "Mixed" in their name.
        var plain = gender == Gender.Mixed && name.StartsWith("Mixed ", StringComparison.OrdinalIgnoreCase) ? name[6..] : name;
        return $"{(gender == Gender.Male ? "Boys" : gender == Gender.Female ? "Girls" : "Mixed")} {LowerFirst(EventLabel(plain, environment))}";
    }

    /// <summary>A gap between two times: "0.57 seconds", or "1:02.69" from a minute up.</summary>
    internal static string TimeGap(double seconds)
    {
        seconds = Math.Round(seconds, 2);
        return seconds < 60 ? $"{Time(seconds)} seconds" : Time(seconds);
    }

    /// <summary>The OHSAA outdoor meet, seated division included. Kent State and Ohio State host ordinary meets.</summary>
    internal static bool IsStateMeet(string meetName) => StateMeet().IsMatch(MeetLabel(meetName).Trim());

    private static readonly string[] Words = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];

    internal static string NumberWord(int n) => n is >= 0 and <= 10 ? Words[n] : n.ToString(CultureInfo.InvariantCulture);
}
