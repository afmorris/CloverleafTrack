using System.Globalization;
using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Home;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Seasons;
using static CloverleafTrack.Services.PageText;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>Words the season wrap page. The numbers come from <see cref="SeasonWrapCalculator"/> and the meets index.</summary>
public static class SeasonWrapPageBuilder
{
    private const int LeadersPerTeam = 3;
    /// <summary>A record this old is worth naming in the summary.</summary>
    private const int LongStanding = 10;
    /// <summary>The places that stand on the podium at State.</summary>
    private const int Podium = 8;

    /// <param name="season">The season on the meets index. Null when it has no meets.</param>
    /// <param name="breaks">Every record broken in the season, oldest first.</param>
    /// <param name="statePlaces">Places at the season's State meets, of any kind; only the outdoor OHSAA ones are used.</param>
    public static SeasonWrapPageViewModel Build(SeasonWrapViewModel wrap, SeasonMeetsViewModel? season, IReadOnlyList<RecordBreakDto> breaks, IReadOnlyList<SeasonPlaceDto> statePlaces, DateTime today)
    {
        today = today.Date;
        var page = new SeasonWrapPageViewModel
        {
            Wrap = wrap,
            Label = SeasonLabel(wrap.Name),
            Previous = Link(wrap.PreviousSeasonName),
            Next = Link(wrap.NextSeasonName)
        };
        var over = season == null ? wrap.EndDate.Date < today : HomePageBuilder.IsOver(season, today);
        if (!wrap.HasData || season == null)
        {
            page.Lede = over ? "No results from this season are on file." : "No results yet.";
            return page;
        }

        var meets = MeetsPageBuilder.CountMeets(season.Meets.Where(m => !MeetsPageBuilder.IsUpcoming(m, today)));
        page.Lede = Lede(wrap, breaks, statePlaces);
        page.Note = wrap.IsPartialData ? "Only some results from this season are on file, mostly the ones that scored."
            : over ? null : $"The season so far, through {wrap.ThroughDate!.Value.ToString("MMMM d", CultureInfo.InvariantCulture)}.";
        page.Counts = new[]
        {
            wrap.IsPartialData ? Number(wrap.Results, "mark") : Number(wrap.PRs, "personal record"),
            Number(wrap.SchoolRecordsSet, "school record", true),
            Number(wrap.AthletesCompeted, "athlete"),
            Number(meets, "meet")
        }.OfType<HomeCountViewModel>().ToList();
        page.Summary = (wrap.SummaryText ?? "").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        // Boys, then girls, outdoors first: the order they are in already.
        page.IndividualRecords = wrap.SchoolRecords.Where(r => !r.IsRelay).Select(Record).ToList();
        page.RelayRecords = wrap.SchoolRecords.Where(r => r.IsRelay).Select(Record).ToList();
        if (page.IndividualRecords.Count > 0 && page.RelayRecords.Count > 0)
            page.RecordsNote = $"{UpperFirst(NumberWord(page.IndividualRecords.Count))} individual, {NumberWord(page.RelayRecords.Count)} {(page.RelayRecords.Count == 1 ? "relay" : "relays")}.";

        page.JumpsNote = over ? "Best before the season, then best during it." : "Best before the season, then best so far.";
        page.Jumps = wrap.Improvements.Select(i => new HomeRowViewModel
        {
            Href = $"/roster/{i.Athlete.Slug}",
            Name = i.Athlete.Name,
            Detail = $"{Event(i.Gender, i.EventName, i.Environment)}, {Primes(i.Before)} to {Primes(i.After)}",
            Achievement = i.IsField ? $"+{(i.Difference >= 12 ? Inches(i.Difference) : ShortInches(i.Difference))}" : $"{TimeGap(i.Difference)} faster"
        }).ToList();
        page.Points = Leaders(wrap.GirlsLeaders, "Girls").Concat(Leaders(wrap.BoysLeaders, "Boys"))
            .OrderByDescending(l => l.Points).Select(l => l.Row).ToList();

        if (wrap.DualRecord is { } duals)
        {
            page.DualsNote = string.Join(" ", new[] { Won("Girls", duals.Girls), Won("Boys", duals.Boys) }.OfType<string>());
            page.Duals = duals.Duals.Select(d => new SeasonDualViewModel(
                $"/meets/{d.MeetSlug}",
                d.Opponent.Length > 0 ? d.Opponent : ShortMeetLabel(d.MeetName),
                IsUnknownMeet(d.MeetName) ? d.Date.ToString("yyyy", CultureInfo.InvariantCulture) : d.Date.ToString("MMMM d", CultureInfo.InvariantCulture),
                Score(d.Girls), Score(d.Boys))).ToList();
        }

        page.MeetsText = !over ? "This season’s meets" : meets switch { 1 => "The season’s one meet", 2 => "Both meets", _ => $"All {meets} meets" };
        page.MeetsDetail = over ? "Results from every meet of the season" : "Results so far, and what is coming up";
        return page;
    }

    // ---- the summary ------------------------------------------------------------------------------------------

    /// <summary>One sentence from the best of: State places, the longest-standing record broken, and how many set a personal record.</summary>
    private static string Lede(SeasonWrapViewModel wrap, IReadOnlyList<RecordBreakDto> breaks, IReadOnlyList<SeasonPlaceDto> statePlaces)
    {
        var parts = new List<string>();
        if (State(statePlaces) is { } state) parts.Add(state);

        // The first break of the season in an event is the one that ended the old record.
        var broken = breaks.GroupBy(b => b.EventId).Select(g => g.First()).Where(b => b.OldDate != null).ToList();
        var oldest = broken.MinBy(b => b.OldDate);
        if (oldest != null && oldest.MeetDate.Year - oldest.OldDate!.Value.Year >= LongStanding)
        {
            var others = broken.Count == 1 ? "" : broken.Count == 2 ? " and one other" : $" and {NumberWord(broken.Count - 1)} others";
            parts.Add($"a {LowerFirst(Event(oldest.Gender, oldest.EventName, oldest.Environment))} record from {oldest.OldDate.Value.Year}{others} broken");
        }
        else if (wrap.SchoolRecordsSet > 0) // "Set", not "broken": some are the first mark on file in an event, and still stand.
            parts.Add(wrap.SchoolRecordsSet == 1 ? "a school record set" : $"{NumberWord(wrap.SchoolRecordsSet)} school records set");

        if (!wrap.IsPartialData && wrap.AthletesWithPRs > 0)
            parts.Add(wrap.AthletesWithPRs == 1 ? "one athlete who set a personal record" : $"{NumberWord(wrap.AthletesWithPRs)} athletes who set a personal record");
        if (parts.Count == 0)
            return wrap.TopTenMarks > 0
                ? $"{UpperFirst(NumberWord(wrap.TopTenMarks))} {(wrap.TopTenMarks == 1 ? "mark is" : "marks are")} still in the all-time top 10."
                : $"{UpperFirst(NumberWord(wrap.Results))} {(wrap.Results == 1 ? "mark" : "marks")} on file.";

        return UpperFirst(parts.Count < 3 ? JoinNames(parts) : $"{string.Join(", ", parts.Take(parts.Count - 1))}, and {parts[^1]}") + ".";
    }

    private static string? State(IReadOnlyList<SeasonPlaceDto> places)
    {
        var podium = places.Where(p => p.Place <= Podium && IsStateMeet(p.MeetName)).ToList();
        if (podium.Count == 0) return null;
        var titles = podium.Where(p => p.Place == 1).ToList();
        if (titles.Count > 1) return $"{NumberWord(titles.Count)} State titles";

        var best = podium.MinBy(p => p.Place)!;
        var where = $"in the {LowerFirst(Event(best.Gender, best.EventName, best.Environment))}";
        return best.Place == 1 ? $"a State title {where}" : $"{PlaceWord(best.Place)} place at State {where}";
    }

    // ---- rows -------------------------------------------------------------------------------------------------

    private static HomeRowViewModel Record(WrapSchoolRecord r)
    {
        var note = !r.StillRecord ? ", since broken" : r.TimesBroken == 2 ? ", broken twice" : r.TimesBroken > 2 ? $", broken {NumberWord(r.TimesBroken)} times" : "";
        var names = r.Holders.Select(h => h.Name).ToList();
        return new HomeRowViewModel
        {
            Href = r.IsRelay || names.Count == 0 ? EventHref(r.EventKey) : $"/roster/{r.Holders[0].Slug}",
            Name = names.Count == 0 ? "Names not on file" : r.IsRelay ? string.Join(", ", LastNames(names)) : names[0],
            Detail = Event(r.Gender, r.EventName, r.Environment) + note,
            Mark = Primes(r.Mark)
        };
    }

    private static IEnumerable<(decimal Points, HomeRowViewModel Row)> Leaders(List<WrapScoringLeader> leaders, string team) =>
        leaders.Take(LeadersPerTeam).Select(l => (l.Points, new HomeRowViewModel
        {
            Href = $"/roster/{l.Athlete.Slug}",
            Name = l.Athlete.Name,
            Detail = team,
            Mark = l.Points.ToString("0.##", CultureInfo.InvariantCulture)
        }));

    private static string? Won(string team, WrapRecord r)
    {
        if (!r.Any) return null;
        var all = r.Wins + r.Losses + r.Ties;
        var tied = r.Ties == 0 ? "" : $" and tied {r.Ties}";
        if (all == 1) return $"{team} {(r.Wins == 1 ? "won" : r.Ties == 1 ? "tied" : "lost")} the only one.";
        return r.Wins == all ? $"{team} won all {all}." : $"{team} won {(r.Wins == 0 ? "none" : r.Wins)}{tied} of {all}.";
    }

    /// <summary>"W 112-16" to "Won 112–16".</summary>
    private static string? Score(string cell) => cell.Length < 2 ? null
        : $"{cell[0] switch { 'W' => "Won", 'L' => "Lost", _ => "Tied" }} {cell[2..].Replace('-', '–')}";

    private static HomeCountViewModel? Number(int n, string label, bool record = false) =>
        n == 0 ? null : new HomeCountViewModel(n.ToString("N0", CultureInfo.InvariantCulture), n == 1 ? label : $"{label}s", record);

    private static SeasonLinkViewModel? Link(string? season) => season == null ? null : new SeasonLinkViewModel($"/seasons/{season}/wrap", SeasonLabel(season));

    private static string Event(Gender gender, string name, Environment environment) => TeamEventLabel(gender, name, environment);
}
