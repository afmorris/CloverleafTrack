using System.Globalization;
using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Home;
using CloverleafTrack.ViewModels.Meets;
using Slugify;
using static CloverleafTrack.Services.PageText;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

public class HomePageData
{
    public MeetsIndexViewModel Index { get; init; } = new();
    public LatestMeetDto? Latest { get; init; }
    /// <summary>The latest meet in full. Only needed while <see cref="HomePageBuilder.IsRecent"/>.</summary>
    public MeetDetailsViewModel? LatestDetails { get; init; }
    public string? LatestSlug { get; init; }
    /// <summary>Every record broken in the latest meet's season.</summary>
    public List<RecordBreakDto> Records { get; init; } = [];
    public List<ReturningMarkDto> Returning { get; init; } = [];
    public DateTime? FirstPractice { get; init; }
}

/// <summary>Decides what the home page is about today, and words it.</summary>
public static class HomePageBuilder
{
    private const int RecordRows = 4, ReturningAthletes = 6, ReturningRelays = 2, PersonalRecordRows = 8, UpcomingRows = 3;
    /// <summary>"5th all-time" means little in an event only seven people have tried.</summary>
    private const int EnoughAthletes = 10;
    /// <summary>A record this old is worth a sentence of its own.</summary>
    private const int LongStanding = 10;

    /// <summary>A meet is the news for two weeks, or for four while the season has more to come.</summary>
    public static bool IsRecent(LatestMeetDto? latest, MeetsIndexViewModel index, DateTime today)
    {
        if (latest == null || IsUnknownMeet(latest.Name)) return false;
        var days = (today.Date - latest.Date.Date).Days;
        var more = index.Seasons.FirstOrDefault(s => s.SeasonName == latest.SeasonName)?.Meets.Any(m => MeetsPageBuilder.IsUpcoming(m, today.Date)) == true;
        return days <= (more ? 28 : 14);
    }

    /// <summary>
    /// The newest meet, unless one up to two days earlier has bigger news: a quiet Sunday meet should not push Saturday's
    /// school records off the page. Records count most, then top 10 marks, then personal records.
    /// </summary>
    public static LatestMeetDto? Pick(IReadOnlyList<LatestMeetDto> completed)
    {
        if (completed.Count == 0) return null;
        var newest = completed.Max(m => m.Date.Date);
        return completed.Where(m => (newest - m.Date.Date).Days <= 2 && !IsUnknownMeet(m.Name))
            .OrderByDescending(m => m.HasRecord).ThenByDescending(m => m.HasTopTen).ThenByDescending(m => m.HasPersonalRecord)
            .ThenByDescending(m => m.Date).ThenByDescending(m => m.Id)
            .FirstOrDefault() ?? completed.OrderByDescending(m => m.Date).First();
    }

    /// <summary>
    /// A season with nothing left on the schedule is only over from June on. Before that the next meets may just not be
    /// entered yet, such as between the indoor and outdoor seasons.
    /// </summary>
    private static bool IsOver(SeasonMeetsViewModel season, DateTime today) =>
        season.EndDate.Date < today || (today >= new DateTime(season.EndDate.Year, 6, 1) && !season.Meets.Any(m => MeetsPageBuilder.IsUpcoming(m, today)));

    /// <summary>The year this school year's seniors graduate.</summary>
    public static int GraduatingYear(DateTime today) => today.Month >= 8 ? today.Year + 1 : today.Year;

    public static HomePageViewModel Build(HomePageData data, DateTime today)
    {
        today = today.Date;
        var upcoming = data.Index.Seasons.SelectMany(s => s.Meets).Where(m => MeetsPageBuilder.IsUpcoming(m, today)).OrderBy(m => m.Date).ToList();
        var after = data.LatestDetails != null && IsRecent(data.Latest, data.Index, today);
        var page = after
            ? AfterMeet(data, data.LatestDetails!, today)
            : BetweenMeets(data, upcoming, today);

        page.Upcoming = upcoming.Take(after ? 1 : UpcomingRows).Select(MeetsPageBuilder.Upcoming).ToList();
        page.Description = "Cloverleaf Colts track & field: school records, every athlete's career page, and meet results going back decades.";
        return page;
    }

    // ---- after a meet -----------------------------------------------------------------------------------------

    private static HomePageViewModel AfterMeet(HomePageData data, MeetDetailsViewModel meet, DateTime today)
    {
        var page = MeetPageBuilder.Build(meet, today);
        var records = data.Records.Where(r => r.MeetId == data.Latest!.Id).ToList();
        var when = When(meet.Date.Date, today);
        var (heading, lede) = News(page, meet, records, when);

        // The one record in the headline is not said twice.
        var best = records.Count == 1 ? page.Best.Where(b => !b.IsRecord).ToList() : page.Best;
        var said = page.Best.Select(b => b.PerformanceId).ToHashSet();
        var prs = page.PersonalRecords == 0 ? [] : Mixed(page.Teams.SelectMany(t => t.Groups)
            .Select(g => g.Results.Where(r => r.IsPersonalRecord && !said.Contains(r.PerformanceId)).ToList()).ToList());

        var result = new HomePageViewModel
        {
            Heading = heading,
            Lede = lede,
            ActionHref = $"/meets/{data.LatestSlug}",
            ActionText = "See how everyone did",
            Counts = new[]
            {
                Number(page.SchoolRecords, "school record", true),
                Number(page.PersonalRecords, "personal record"),
                Number(page.TopTens, page.TopTens == 1 ? "mark in the all-time top 10" : "marks in the all-time top 10", noun: false),
                Number(page.Marks, "performance")
            }.OfType<HomeCountViewModel>().ToList(),
            Best = best,
            PersonalRecords = prs.Take(PersonalRecordRows).ToList(),
            PersonalRecordsNote = PersonalRecordsNote(page, prs.Count)
        };

        // A meet without much to list still gets a full page: the season's records, minus the one in the headline.
        var season = data.Index.Seasons.FirstOrDefault(s => s.SeasonName == data.Latest!.SeasonName);
        if (season != null && result.Best.Count == 0 && result.PersonalRecords.Count == 0)
            AddRecords(result, data.Records.Where(r => records.Count != 1 || r.EventId != records[0].EventId), over: false);
        return result;
    }

    /// <summary>Why the list is shorter than the number above it.</summary>
    private static string? PersonalRecordsNote(MeetPageViewModel page, int more)
    {
        if (more > PersonalRecordRows) return $"{UpperFirst(NumberWord(PersonalRecordRows))} of the day’s {NumberWord(page.PersonalRecords)}.";
        if (more == 0 || more == page.PersonalRecords) return null;

        var above = page.Best.Where(b => b.IsPersonalRecord).ToList();
        var names = above.All(b => b.People.Count == 1) ? above.Select(b => b.People[0].Name).Distinct().ToList() : [];
        return names.Count is > 0 and <= 3
            ? $"With {JoinNames(LastNames(names))}, that makes {NumberWord(page.PersonalRecords)}."
            : $"With the ones above, that makes {NumberWord(page.PersonalRecords)}.";
    }

    private static (string Heading, string? Lede) News(MeetPageViewModel page, MeetDetailsViewModel meet, List<RecordBreakDto> records, string when)
    {
        var at = $"the {MeetName(meet.Name)}";
        var team = MeetsPageBuilder.TeamResult(meet.TeamResult);
        var where = $"That was at {at}.{(team == null ? "" : $" {team}.")}";

        if (records.Count == 1)
        {
            var r = records[0];
            if (r.OldDate == null)
                return ($"A new school record was set {when}.",
                    $"{Holder(r.AthleteName, r.RelayNames)} {Verb(r)} {Mark(r.TimeSeconds, r.DistanceInches)} in the {LowerFirst(Event(r.Gender, r.EventName, r.Environment))} at {at}, Cloverleaf’s first mark in the event.");

            var old = r.OldDate is { } d && meet.Date.Year - d.Year >= 2 ? $"A record from {d.Year}" : "A school record";
            var gap = Gap(r);
            return ($"{old} fell {when}.",
                $"{Holder(r.AthleteName, r.RelayNames)} {Verb(r)} {Mark(r.TimeSeconds, r.DistanceInches)} in the {LowerFirst(Event(r.Gender, r.EventName, r.Environment))} at {at}{(gap == null ? "" : $", {gap} than the old school record")}.");
        }

        if (records.Count > 1) return ($"{UpperFirst(NumberWord(records.Count))} school records {(records.All(r => r.OldDate != null) ? "fell" : "were set")} {when}.", where);
        if (page.TopTens > 0) return ($"{UpperFirst(NumberWord(page.TopTens))} mark{(page.TopTens == 1 ? "" : "s")} made the all-time top 10 {when}.", where);
        if (page.PersonalRecords > 0) return ($"{UpperFirst(NumberWord(page.PersonalRecords))} personal record{(page.PersonalRecords == 1 ? "" : "s")} {when}.", where);
        return ($"{UpperFirst(MeetName(meet.Name))} results are in.", team == null ? null : $"{team}.");
    }

    /// <summary>
    /// "on Saturday" while there is only one it can be, then "on May 23". Never "today": the live site is a copy made
    /// overnight, so the page is read the day after it is written.
    /// </summary>
    private static string When(DateTime date, DateTime today) => (today - date).Days < 6 ? $"on {date.DayOfWeek}" : $"on {Day(date)}";

    /// <summary>One from each event group in turn, so a short list is not eight sprinters.</summary>
    private static List<MeetResultViewModel> Mixed(List<List<MeetResultViewModel>> groups) =>
        Enumerable.Range(0, groups.Select(g => g.Count).DefaultIfEmpty().Max())
            .SelectMany(i => groups.Where(g => g.Count > i).Select(g => g[i]))
            .DistinctBy(r => r.PerformanceId)
            .ToList();

    private static HomeCountViewModel? Number(int n, string label, bool record = false, bool noun = true) =>
        n == 0 ? null : new HomeCountViewModel(n.ToString("N0", CultureInfo.InvariantCulture), noun && n != 1 ? $"{label}s" : label, record);

    // ---- between meets ----------------------------------------------------------------------------------------

    private static HomePageViewModel BetweenMeets(HomePageData data, List<MeetListItemViewModel> upcoming, DateTime today)
    {
        var season = data.Index.Seasons.FirstOrDefault(s => s.SeasonName == data.Latest?.SeasonName);
        var over = season != null && IsOver(season, today);
        var (heading, lede) = Next(data, upcoming, season, over, today);
        var page = new HomePageViewModel { Heading = heading, Lede = lede };
        if (season == null) return page;

        var label = SeasonLabel(season.SeasonName);
        page.ActionHref = $"/seasons/{season.SeasonName}/wrap";
        page.ActionText = $"See the {label} season";
        page.CountsTitle = $"The {label} season";
        page.Counts = new[]
        {
            Number(MeetScoreCalculator.IsCompleteEra(season.StartDate) ? season.TotalPRs : 0, "personal record"),
            Number(season.SchoolRecordEvents, "school record", true),
            Number(data.Latest!.SeasonAthletes, "athlete"),
            Number(season.Meets.Count(m => !MeetsPageBuilder.IsUpcoming(m, today)), "meet")
        }.OfType<HomeCountViewModel>().ToList();

        AddRecords(page, data.Records, over);
        if (over) page.Returning = Returning(data.Returning, today);
        return page;
    }

    /// <summary>One row per event: the mark that stands, against the record from before the season.</summary>
    private static void AddRecords(HomePageViewModel page, IEnumerable<RecordBreakDto> records, bool over)
    {
        var broken = records.GroupBy(r => r.EventId).Select(g => (Now: g.Last(), Old: g.First().OldDate)).ToList();
        var shown = broken.OrderBy(r => r.Old ?? DateTime.MaxValue).ThenByDescending(r => r.Now.MeetDate).Take(RecordRows).ToList();
        page.Records = shown.Select(r => Record(r.Now, r.Old)).ToList();
        // The first mark ever in an event is a record, but nothing fell.
        page.RecordsTitle = shown.All(r => r.Old != null) ? "Records that fell" : "New school records";
        page.RecordsNote = broken.Count <= RecordRows ? null
            : $"The longest-standing records broken {(over ? "last" : "this")} season.";
    }

    private static (string Heading, string? Lede) Next(HomePageData data, List<MeetListItemViewModel> upcoming, SeasonMeetsViewModel? season, bool over, DateTime today)
    {
        var look = season == null ? null : over ? "here’s the season Cloverleaf just had" : "here’s the season so far";
        var next = upcoming.FirstOrDefault();

        if (data.FirstPractice is { } practice && practice.Date >= today && !(next?.Date.Date < practice.Date))
            return ($"Practice starts {Day(practice)}.", look == null ? null : practice.Date == today ? $"{UpperFirst(look)}." : $"Until then, {look}.");

        if (next != null)
        {
            var first = season == null || over;
            var city = MeetsPageBuilder.IsKnownPlace(next.LocationCity) ? $" in {next.LocationCity}" : "";
            return ($"The {(first ? "first" : "next")} meet is {Day(next.Date)}.",
                $"It’s the {MeetName(next.Name)}{city}.{(look == null ? "" : next.Date.Date == today ? $" {UpperFirst(look)}." : $" Until then, {look}.")}");
        }

        return season == null
            ? ("Cloverleaf track and field", null)
            : !over ? ($"The {SeasonLabel(season.SeasonName)} season is underway.", "Here’s how it’s going. The next meets aren’t posted yet.")
            : ($"The {SeasonLabel(season.SeasonName)} season is over.", "Here’s how it went. The next schedule isn’t posted yet.");
    }

    private static HomeRowViewModel Record(RecordBreakDto r, DateTime? old)
    {
        var place = r.Place is { } p and <= 3 ? $"{(p == 1 ? "first" : p == 2 ? "second" : "third")} " : "";
        var stood = old is { } o && r.MeetDate.Year - o.Year >= LongStanding ? $". The old record stood since {o.Year}." : "";
        return new HomeRowViewModel
        {
            Href = Href(r.AthleteName, r.EventKey),
            Name = Holder(r.AthleteName, r.RelayNames),
            Detail = $"{Event(r.Gender, r.EventName, r.Environment)}, {place}{At(r.MeetName)}{stood}",
            Mark = Mark(r.TimeSeconds, r.DistanceInches)
        };
    }

    /// <summary>
    /// Each returning athlete once, at their highest all-time place (outdoor first), then the relay records whose whole lineup is back.
    /// </summary>
    private static List<HomeRowViewModel> Returning(List<ReturningMarkDto> marks, DateTime today)
    {
        var athletes = marks
            .Where(m => m.AthleteName != null && (m.Rank == 1 || m.EventAthletes >= EnoughAthletes))
            .GroupBy(m => m.AthleteName)
            .Select(g => g.OrderBy(m => m.EventAthletes < EnoughAthletes).ThenBy(m => m.Environment == Environment.Indoor).ThenBy(m => m.Rank).ThenByDescending(m => m.EventMarks).First())
            .OrderBy(m => m.Rank).ThenByDescending(m => m.EventMarks)
            .Take(ReturningAthletes);
        var relays = marks.Where(m => m.AthleteName == null && m.Rank == 1).OrderByDescending(m => m.EventMarks).ThenBy(m => m.EventKey).Take(ReturningRelays);

        return athletes.Concat(relays).OrderBy(m => m.Rank).ThenBy(m => m.AthleteName == null).Select(m => new HomeRowViewModel
        {
            Href = Href(m.AthleteName, m.EventKey),
            Name = Holder(m.AthleteName, m.RelayNames),
            Detail = m.AthleteName == null
                ? $"{Event(m.Gender, m.EventName, m.Environment)}, {(Names(m.RelayNames).Length == 2 ? "both" : $"all {NumberWord(Names(m.RelayNames).Length)}")} back"
                : Sentence(ClassYearCalculator.GetClassAtTimeOfPerformance(m.GraduationYear, today), EventLabel(m.EventName, m.Environment)),
            Mark = Mark(m.TimeSeconds, m.DistanceInches),
            Achievement = m.Rank == 1 ? "School record" : $"{Ordinal(m.Rank)} all-time"
        }).ToList();
    }

    private static string Sentence(string? year, string label) => year == null ? label : $"{year}, {LowerFirst(label)}";

    // ---- words ------------------------------------------------------------------------------------------------

    private static string Day(DateTime date) => date.ToString("MMMM d", CultureInfo.InvariantCulture);

    /// <summary>"Girls indoor high jump".</summary>
    private static string Event(Gender gender, string name, Environment environment) =>
        $"{(gender == Gender.Male ? "Boys" : gender == Gender.Female ? "Girls" : "Mixed")} {LowerFirst(EventLabel(name, environment))}";

    /// <summary>To follow "the".</summary>
    private static string MeetName(string name)
    {
        var label = ShortMeetLabel(name);
        if (label.EndsWith(" District", StringComparison.Ordinal) || label.EndsWith(" Regional", StringComparison.Ordinal)) label += " meet";
        return label.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? label[4..] : label;
    }

    private static string At(string meetName)
    {
        var label = ShortMeetLabel(meetName);
        return label.StartsWith("State Championships", StringComparison.Ordinal) ? "at State"
            : label.StartsWith("Division ", StringComparison.Ordinal) && label.EndsWith(" District", StringComparison.Ordinal) ? "at Districts"
            : label.StartsWith("Division ", StringComparison.Ordinal) && label.EndsWith(" Regional", StringComparison.Ordinal) ? "at Regionals"
            : $"at the {MeetName(meetName)}";
    }

    private static string[] Names(string? relay) => (relay ?? "").Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string Holder(string? athlete, string? relay) => athlete ?? (Names(relay) is { Length: > 0 } names ? string.Join(", ", LastNames(names)) : "Names not on file");

    private static string Href(string? athlete, string eventKey) => athlete == null ? EventHref(eventKey) : $"/roster/{new SlugHelper().GenerateSlug(athlete)}";

    private static string Mark(double? time, double? distance) => time.HasValue ? Time(time.Value) : Inches(distance ?? 0);

    private static string Verb(RecordBreakDto r) => r.TimeSeconds.HasValue ? "ran" : IsVertical(r) ? "cleared" : r.EventCategory == EventCategory.Throws || r.EventType == EventType.ThrowsRelay ? "threw" : "jumped";

    private static bool IsVertical(RecordBreakDto r) => r.EventName.Contains("High Jump", StringComparison.OrdinalIgnoreCase) || r.EventName.Contains("Vault", StringComparison.OrdinalIgnoreCase);

    /// <summary>Race gaps read like a clock ("0:02.69 faster"), field gaps like a tape ("10.5″ farther").</summary>
    private static string? Gap(RecordBreakDto r)
    {
        if (r is { TimeSeconds: { } time, OldTimeSeconds: { } oldTime })
        {
            var gap = Math.Round(oldTime - time, 2);
            return gap <= 0 ? null : string.Create(CultureInfo.InvariantCulture, $"{(int)(gap / 60)}:{gap % 60:00.00} faster");
        }

        if (r is not { DistanceInches: { } distance, OldDistanceInches: { } oldDistance } || distance <= oldDistance) return null;
        var more = distance - oldDistance;
        return $"{(more >= 12 ? Inches(more) : string.Create(CultureInfo.InvariantCulture, $"{more:0.##}″"))} {(IsVertical(r) ? "higher" : "farther")}";
    }
}
