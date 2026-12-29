using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Athletes;
using CloverleafTrack.ViewModels.Leaderboard;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Seasons;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Web.ShareCards;

/// <summary>Picks what each page category's share card says, from the same view models the pages use. Pure. issue #46.</summary>
public static class ShareCardFactory
{
    private const string Dot = "  ·  ";

    /// <summary>Below this many marks in an event a percentile says little (a lone mark is always the 100th).</summary>
    private const int MinMarksForPercentile = 10;

    /// <summary>Sections with one generic card each, served at /cards/{section}.png.</summary>
    private static readonly Dictionary<string, ShareCard> Sections = new()
    {
        ["home"] = new("Cloverleaf Colts", "Track & Field", "Athletes, meets, results and school records"),
        ["roster"] = new("Roster", "Athletes & Alumni", "Personal records and career stats for every Colt"),
        ["events"] = new("Records", "School Records", "The best mark in every event and relay"),
        ["meets"] = new("Meets", "Meet Schedule & Results", "Every meet, season by season"),
        ["seasons"] = new("Seasons", "Season by Season", "Results, records and season wraps")
    };

    public static ShareCard? ForSection(string section) => Sections.GetValueOrDefault(section);

    public static ShareCard ForAthlete(AthleteDetailsViewModel athlete)
    {
        var best = athlete.PersonalRecords
            .OrderBy(r => r.IsRelay)
            .ThenByDescending(r => r.EventMarkCount >= MinMarksForPercentile ? r.Percentile ?? 0 : 0)
            .ThenBy(r => r.AllTimeRank ?? int.MaxValue) // in a big event #1 and #2 can share the top percentile
            .ThenBy(r => r.EventCategorySortOrder).ThenBy(r => r.EventSortOrder)
            .FirstOrDefault();

        var notes = new List<string>();
        if (best?.IsSchoolRecord == true)
            notes.Add(athlete.TotalSchoolRecords > 1 ? $"One of {athlete.TotalSchoolRecords} school records held" : "School record");
        else if (best?.AllTimeRank is <= 10) notes.Add($"#{best.AllTimeRank} all-time");

        if (best?.IsSchoolRecord != true && athlete.TotalSchoolRecords > 0)
            notes.Add($"Holds {Count(athlete.TotalSchoolRecords, "school record")}");

        return new ShareCard("Athlete", athlete.FullName, $"Class of {athlete.GraduationYear}",
            best == null ? null : AthleteWrapCalculator.Label(best.EventName, best.Environment), best?.Performance, Join(notes), Achievement: true);
    }

    public static ShareCard ForMeet(MeetDetailsViewModel meet)
    {
        var subtitle = Join([meet.Date.ToString("MMMM d, yyyy"), meet.LocationName.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase) ? null : meet.LocationName]);
        if (meet.TotalPerformances == 0) return new ShareCard("Meet", meet.Name, subtitle);

        var records = meet.TotalSchoolRecords > 0 ? Count(meet.TotalSchoolRecords, "school record") : null;
        var athletes = meet.UniqueAthletes > 0 ? Count(meet.UniqueAthletes, "athlete") : null;

        // PR counts before the complete-results era are inflated by missing earlier marks, so those meets lead with results instead.
        return meet.TotalPRs > 0 && MeetScoreCalculator.IsCompleteEra(meet.Date)
            ? new ShareCard("Meet results", meet.Name, subtitle, "Personal records", meet.TotalPRs.ToString("N0"), Join([records, athletes]))
            : new ShareCard("Meet results", meet.Name, subtitle, "Results", meet.TotalPerformances.ToString("N0"), Join([records, athletes]));
    }

    /// <summary>Expects the all-time scope: a season scope would name that season's best as the school record.</summary>
    public static ShareCard ForEvent(EventPageViewModel evt)
    {
        var subtitle = Join([evt.GenderLabel, evt.Environment == Environment.Indoor ? "Indoor" : "Outdoor"]);
        return new ShareCard("All-time leaderboard", evt.EventName, subtitle, $"{evt.RecordLabel}{Dot}{evt.Record.Year}", evt.Record.Mark,
            string.Join(" / ", evt.Record.Holders.Select(h => h.Replace(' ', '\u00a0')))); // no line break inside a name
    }

    public static ShareCard ForSeason(SeasonWrapViewModel season)
    {
        var title = $"{PageText.SeasonLabel(season.Name)} season";
        if (!season.HasData) return new ShareCard("Cloverleaf Colts", title);

        var subtitle = Join([Count(season.Meets, "meet"), Count(season.AthletesCompeted, "athlete"), season.InProgress ? "so far" : null]);
        var records = season.SchoolRecordsSet > 0 ? $"{Count(season.SchoolRecordsSet, "school record")} set" : null;

        // Same rule as the wrap page: seasons with scoring-only data show marks recorded, not PRs.
        return season.IsPartialData
            ? new ShareCard("Cloverleaf Colts", title, subtitle, "Marks recorded", season.Results.ToString("N0"), records, Achievement: true)
            : new ShareCard("Cloverleaf Colts", title, subtitle, "Personal records", season.PRs.ToString("N0"), records, Achievement: true);
    }

    private static string Count(int n, string noun) => $"{n:N0} {noun}{(n == 1 ? "" : "s")}";

    private static string Join(IEnumerable<string?> parts) => string.Join(Dot, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
}
