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
        ["events"] = new("Events", "All-Time Leaderboards", "Top marks in every event, indoor and outdoor"),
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
            best == null ? null : AthleteWrapCalculator.Label(best.EventName, best.Environment), best?.Performance, Join(notes));
    }

    public static ShareCard ForMeet(MeetDetailsViewModel meet)
    {
        var subtitle = Join([meet.Date.ToString("MMMM d, yyyy"), meet.LocationName]);
        if (meet.TotalPerformances == 0) return new ShareCard("Meet", meet.Name, subtitle);

        var records = meet.TotalSchoolRecords > 0 ? Count(meet.TotalSchoolRecords, "school record") : null;
        var athletes = meet.UniqueAthletes > 0 ? Count(meet.UniqueAthletes, "athlete") : null;

        // PR counts before the complete-results era are inflated by missing earlier marks, so those meets lead with results instead.
        return meet.TotalPRs > 0 && MeetScoreCalculator.IsCompleteEra(meet.Date)
            ? new ShareCard("Meet results", meet.Name, subtitle, "Personal records", meet.TotalPRs.ToString("N0"), Join([records, athletes]))
            : new ShareCard("Meet results", meet.Name, subtitle, "Results", meet.TotalPerformances.ToString("N0"), Join([records, athletes]));
    }

    /// <summary>Expects the all-time scope: a season scope would name that season's best as the school record.</summary>
    public static ShareCard ForEvent(LeaderboardDetailsViewModel evt)
    {
        var record = evt.SchoolRecordProgression.FirstOrDefault(p => p.IsCurrentRecord);
        var subtitle = Join([evt.GenderLabel, evt.Environment == Environment.Indoor ? "Indoor" : "Outdoor"]);
        if (record == null) return new ShareCard("All-time leaderboard", evt.EventName, subtitle);

        var holder = string.Join(" / ", record.AthleteName.Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return new ShareCard("All-time leaderboard", evt.EventName, subtitle, $"School record{Dot}{record.MeetDate.Year}", record.Performance, holder);
    }

    public static ShareCard ForSeason(SeasonWrapViewModel season)
    {
        var title = $"{season.Name} Season";
        if (!season.HasData) return new ShareCard("Season", title);

        var subtitle = Join([Count(season.Meets, "meet"), Count(season.AthletesCompeted, "athlete"), season.InProgress ? "so far" : null]);
        var records = season.SchoolRecordsSet > 0 ? $"{Count(season.SchoolRecordsSet, "school record")} set" : null;

        // Same rule as the wrap page: seasons with scoring-only data show marks recorded, not PRs.
        return season.IsPartialData
            ? new ShareCard("Season", title, subtitle, "Marks recorded", season.Results.ToString("N0"), records)
            : new ShareCard("Season", title, subtitle, "Personal records", season.PRs.ToString("N0"), records);
    }

    private static string Count(int n, string noun) => $"{n:N0} {noun}{(n == 1 ? "" : "s")}";

    private static string Join(IEnumerable<string?> parts) => string.Join(Dot, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
}
