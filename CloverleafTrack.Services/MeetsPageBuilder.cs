using System.Globalization;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Meets;
using static CloverleafTrack.Services.PageText;

namespace CloverleafTrack.Services;

/// <summary>Turns every meet on file into the Meets page: one list per season, newest month first, with what is coming up on top.</summary>
public static class MeetsPageBuilder
{
    public static MeetsPageViewModel Build(MeetsIndexViewModel index, DateTime today) => new()
    {
        Lede = Lede(index, today.Date),
        UpcomingMeets = index.UpcomingMeets,
        FirstYear = index.Seasons.SelectMany(s => s.Meets).Select(m => (int?)m.Date.Year).Min(),
        Seasons = index.Seasons.Select(s => Season(s, today.Date)).ToList()
    };

    private static string Lede(MeetsIndexViewModel index, DateTime today)
    {
        if (index.Seasons.FirstOrDefault() is not { Meets.Count: > 0 } season) return "No meets on file yet.";
        var upcoming = season.Meets.Where(m => IsUpcoming(m, today)).ToList();
        var toGo = CountMeets(upcoming);
        var done = CountMeets(season.Meets) - toGo;

        if (upcoming.Count > 0)
        {
            var next = upcoming[0];
            var when = next.Date.Date == today ? "today" : $"on {next.Date.ToString("MMMM d", CultureInfo.InvariantCulture)}";
            return done == 0
                ? $"{Count(toGo, "meet")} this season. The first is {ShortMeetLabel(next.Name)} {when}."
                : $"{done} down, {toGo} to go. Next is {ShortMeetLabel(next.Name)} {when}.";
        }

        var first = season.Meets[0];
        var last = season.Meets[^1];
        var end = ShortMeetLabel(last.Name).StartsWith("State ", StringComparison.Ordinal) ? "State" : Month(last.Date);
        var span = Month(first.Date) == end || season.Meets.Any(m => IsUnknownMeet(m.Name)) ? "" : $", from {Month(first.Date)} to {end}";
        var over = season.EndDate.Date < today;
        var which = !over ? "this season" : season.EndDate.AddYears(1) >= today ? "last season" : $"in {SeasonLabel(season.SeasonName)}";
        var year = season.EndDate.Year;
        return $"{CountMeets(season.Meets)} {which}{span}.{(over ? $" The {year}–{(year + 1) % 100:00} schedule isn’t posted yet." : "")}";
    }

    private static MeetsSeasonViewModel Season(SeasonMeetsViewModel season, DateTime today)
    {
        var countPrs = MeetScoreCalculator.IsCompleteEra(season.StartDate);
        var unknown = season.Meets.Where(m => !IsUpcoming(m, today) && IsUnknownMeet(m.Name)).ToList();
        var known = season.Meets.Except(unknown).ToList();
        var indoor = known.Where(m => m.Indoor).ToList();
        var outdoor = known.Where(m => !m.Indoor).ToList();

        // Newest first puts outdoor on top, until then the indoor meets still to come are the ones people are looking for.
        var halves = indoor.Any(m => IsUpcoming(m, today)) ? new[] { indoor, outdoor } : [outdoor, indoor];
        var months = halves.SelectMany(half => Half(season, half, indoor.Count > 0, countPrs, today)).ToList();
        if (unknown.Count > 0)
            months.Add(new MeetsMonthViewModel { Id = $"unknown-{season.SeasonName}", Title = "Date not on file", Jump = "Date not on file", Meets = unknown.Select(m => Row(m, countPrs)).ToList() });

        return new MeetsSeasonViewModel
        {
            Key = season.SeasonName,
            Label = SeasonLabel(season.SeasonName),
            MeetCount = Count(CountMeets(season.Meets), "meet"),
            PersonalRecords = countPrs && season.TotalPRs > 0 ? Count(season.TotalPRs, "personal record") : null,
            SchoolRecords = season.SchoolRecordEvents > 0 ? Count(season.SchoolRecordEvents, "school record") : null,
            Months = months
        };
    }

    /// <summary>The indoor or outdoor half of a season: what is coming up, then month by month.</summary>
    private static List<MeetsMonthViewModel> Half(SeasonMeetsViewModel season, List<MeetListItemViewModel> meets, bool labelled, bool countPrs, DateTime today)
    {
        if (meets.Count == 0) return [];

        var name = meets[0].Indoor ? "Indoor" : "Outdoor";
        var suffix = meets[0].Indoor ? "-indoor" : "";
        var upcoming = meets.Where(m => IsUpcoming(m, today)).ToList();
        var months = meets.Except(upcoming)
            .GroupBy(m => (m.Date.Year, m.Date.Month))
            .OrderByDescending(g => g.Key)
            .Select(g => new MeetsMonthViewModel
            {
                Id = $"m{g.Key.Year}-{g.Key.Month:00}{suffix}",
                Title = Month(g.First().Date),
                Jump = Month(g.First().Date) + (meets[0].Indoor && season.Meets.Any(m => !m.Indoor && (m.Date.Year, m.Date.Month) == g.Key) ? ", indoor" : ""),
                Meets = g.OrderByDescending(m => m.Date).Select(m => Row(m, countPrs)).ToList()
            }).ToList();
        if (upcoming.Count > 0)
            months.Insert(0, new MeetsMonthViewModel { Id = $"next-{season.SeasonName}{suffix}", Title = "Coming up", Jump = labelled ? $"{name}, coming up" : "Coming up", Meets = upcoming.Select(Upcoming).ToList() });
        if (!labelled) return months;

        var allToCome = upcoming.Count == meets.Count;
        months[0].Group = name;
        months[0].GroupNote = $"{Count(CountMeets(meets), "meet")}{(allToCome ? " coming up" : "")}";
        months[0].HideTitle = allToCome;
        if (allToCome) months[0].Jump = name;
        return months;
    }

    /// <summary>
    /// Before the 2020–21 season only scoring results are on file, so most marks look like PRs. Those meets show no PR count, the
    /// same rule as the share cards.
    /// </summary>
    private static MeetRowViewModel Row(MeetListItemViewModel meet, bool countPrs)
    {
        var unknown = IsUnknownMeet(meet.Name);
        var parts = new[] { unknown ? null : Place(meet), TeamResult(meet.TeamResult), meet.PerformanceCount > 0 ? null : IsFirstDay(meet.Name) ? "Results are with the final day" : "No results yet" };
        return new MeetRowViewModel
        {
            Slug = meet.Slug,
            Name = unknown ? "Meet not on file" : ShortMeetLabel(meet.Name),
            Day = unknown ? null : meet.Date.Day.ToString(CultureInfo.InvariantCulture),
            Detail = Sentence(parts),
            SchoolRecords = meet.SchoolRecordCount > 0 ? Count(meet.SchoolRecordCount, "school record") : null,
            PersonalRecords = countPrs && meet.PRCount > 0 ? Count(meet.PRCount, "PR") : null
        };
    }

    internal static MeetRowViewModel Upcoming(MeetListItemViewModel meet) => new()
    {
        Slug = meet.Slug,
        Name = ShortMeetLabel(meet.Name),
        Detail = Sentence([meet.Date.ToString("dddd, MMMM d", CultureInfo.InvariantCulture), Place(meet)])
    };

    /// <summary>A two-day meet is one meet.</summary>
    internal static int CountMeets(IEnumerable<MeetListItemViewModel> meets) => meets.Count(m => !IsFirstDay(m.Name));

    /// <summary>By date and results, not time of day: most meets are stored at midnight, so today's would already look finished.</summary>
    internal static bool IsUpcoming(MeetListItemViewModel meet, DateTime today) => meet.Date.Date >= today && meet.PerformanceCount == 0;

    private static string? Place(MeetListItemViewModel meet) =>
        IsKnownPlace(meet.LocationCity) ? meet.LocationCity : IsKnownPlace(meet.LocationName) ? meet.LocationName : null;

    internal static bool IsKnownPlace(string? place) => !string.IsNullOrWhiteSpace(place) && !place.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase);

    private static string? Sentence(IEnumerable<string?> parts)
    {
        var text = string.Join(". ", parts.Where(p => !string.IsNullOrEmpty(p)));
        return text.Length == 0 ? null : text;
    }

    private static string Month(DateTime date) => date.ToString("MMMM", CultureInfo.InvariantCulture);

    /// <summary>
    /// "Boys won 84–48, girls won 102–30", "Boys lost to Norton 62–66 and beat Springfield 106–22. Girls beat …", or
    /// "Boys 1st of 8, girls 5th of 8". No full stop at the end. Null when there is nothing to say.
    /// </summary>
    internal static string? TeamResult(TeamResultViewModel? result)
    {
        if (result is null) return null;
        var teams = result.Entries
            .GroupBy(e => e.Gender)
            .OrderBy(g => g.Key)
            .Select(g => (Name: g.Key == Gender.Male ? "Boys" : g.Key == Gender.Female ? "Girls" : "Mixed", Results: g.Where(HasResult).ToList()))
            .Where(t => t.Results.Count > 0)
            .ToList();
        if (teams.Count == 0) return null;

        var several = teams.Any(t => t.Results.Count > 1);
        var sentences = teams.Select(t => $"{t.Name} {(several ? Against(t.Results) : One(t.Results[0]))}").ToList();
        return several ? string.Join(". ", sentences) : string.Join(", ", sentences.Select((s, i) => i == 0 ? s : LowerFirst(s)));
    }

    private static bool HasResult(TeamResultEntryViewModel e) => e.IsDualStyle ? e.OurScore.HasValue && e.OpponentScore.HasValue : e.Place.HasValue;

    private static string One(TeamResultEntryViewModel e) => e.IsDualStyle
        ? $"{(e.OurScore > e.OpponentScore ? "won" : e.OurScore < e.OpponentScore ? "lost" : "tied")} {Score(e)}"
        : $"{Ordinal(e.Place!.Value)}{(e.FieldSize.HasValue ? $" of {e.FieldSize}" : "")}";

    private static string Against(List<TeamResultEntryViewModel> results)
    {
        // The same verb in a row is said once: "beat Coventry 90–38 and Field 77–51".
        var parts = new List<string>();
        string? before = null;
        foreach (var e in results)
        {
            if (!e.IsDualStyle) { parts.Add(One(e)); continue; }
            var verb = e.OurScore > e.OpponentScore ? "beat" : e.OurScore < e.OpponentScore ? "lost to" : "tied";
            parts.Add($"{(verb == before ? "" : $"{verb} ")}{e.OpponentName ?? "the other team"} {Score(e)}");
            before = verb;
        }

        return JoinNames(parts);
    }

    private static string Score(TeamResultEntryViewModel e) =>
        string.Create(CultureInfo.InvariantCulture, $"{e.OurScore:0.##}–{e.OpponentScore:0.##}");
}
