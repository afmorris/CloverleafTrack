using System.Globalization;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Meets;
using Slugify;
using static CloverleafTrack.Services.PageText;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>What the meet page leads with, and how each result is worded. Relays are treated like any other event.</summary>
public static class MeetPageBuilder
{
    private const int BestCount = 5;
    private const int RankedFirst = 3;

    /// <summary>In phone order. On a wide screen the left and right columns each keep this order.</summary>
    private static readonly (string Key, string Name, bool Left)[] GroupOrder =
    [
        ("sprints", "Sprints", true),
        ("distance", "Distance", false),
        ("hurdles", "Hurdles", true),
        ("relays", "Relays", false),
        ("jumps", "Jumps", true),
        ("throws", "Throws", false),
        ("field-relays", "Field event relays", false)
    ];

    public static MeetPageViewModel Build(MeetDetailsViewModel meet, DateTime today)
    {
        var unknown = IsUnknownMeet(meet.Name);
        // A mixed relay belongs to both teams, so it is in both lists. The counts take each result once.
        var girls = Entries(meet.GirlsEvents, "Girls").Concat(Entries(meet.MixedEvents, "Mixed")).ToList();
        var boys = Entries(meet.BoysEvents, "Boys").Concat(Entries(meet.MixedEvents, "Mixed")).ToList();
        var all = girls.Concat(boys).DistinctBy(e => e.Result.PerformanceId).ToList();
        var opponents = all.SelectMany(e => e.Result.Placings).Select(p => p.OpponentSchoolName).OfType<string>().Distinct().Count();

        return new MeetPageViewModel
        {
            Details = meet,
            Heading = unknown ? $"Meet not on file, {meet.Date.Year}" : MeetLabel(meet.Name).Trim(),
            Lede = Lede(meet, all, unknown, today),
            SchoolRecords = all.Count(IsRecord),
            TopTens = all.Count(e => e.TopTen.HasValue),
            PersonalRecords = PersonalRecords(meet, all),
            Marks = all.Count(e => e.Result.HasMark),
            WhenAndWhere = unknown ? null : WhenAndWhere(meet),
            OfficialLinkText = OfficialLinkText(meet, today),
            // Pointless for a single result, and marks from a meet that isn’t on file may not share a day.
            Best = unknown || all.Count < 2 ? [] : Best(all),
            SeriesNote = SeriesNote(all),
            Teams = new[] { Team("girls", "Girls", girls, opponents), Team("boys", "Boys", boys, opponents) }.Where(t => t.Groups.Count > 0).ToList(),
            Strength = Strength(meet.MeetScore),
            Sources = meet.Sources.Select(Source).ToList()
        };
    }

    private sealed record Entry(string Team, MeetEventGroupViewModel Event, MeetPerformanceViewModel Result)
    {
        public bool IsRelay => Event.EventType is EventType.RunningRelay or EventType.FieldRelay or EventType.JumpRelay or EventType.ThrowsRelay;
        public bool IsFieldRelay => Event.EventType is EventType.FieldRelay or EventType.JumpRelay or EventType.ThrowsRelay;
        public int? TopTen => Result.TopTenRank;

        /// <summary>The place in the whole meet. Beating one other school in a dual is not the same thing as winning at an invitational.</summary>
        public int? Place => Result.Placings is [{ OpponentSchoolName: null } only] ? only.Place : null;
    }

    private static List<Entry> Entries(List<MeetEventGroupViewModel> events, string team) =>
        events.SelectMany(e => e.Performances
            // A place with no mark goes below the marks, in the order they finished.
            .OrderBy(p => p.ResultStatus == ResultStatus.NotOnFile ? p.Placings.Select(x => x.Place).DefaultIfEmpty(int.MaxValue).Min() : 0)
            .Select(p => new Entry(team, e, p))).ToList();

    private static MeetSourceViewModel Source(MeetSource s)
    {
        var date = s.PublishedOn?.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        var page = string.IsNullOrWhiteSpace(s.Page) ? null : $"page {s.Page}";
        var issue = string.Join(", ", new[] { date, page }.OfType<string>());
        return new MeetSourceViewModel
        {
            Name = s.Publication,
            Issue = issue.Length == 0 ? null : UpperFirst(issue),
            Short = date == null ? s.Publication : $"{s.Publication}, {date}",
            Headline = s.Headline,
            Covers = s.Covers,
            Url = s.Url,
            LinkText = s.Url == null ? null : s.HeldBy == null ? "See the original" : $"See the page at the {s.HeldBy}",
            // The clipping is one of the site's own files.
            ImagePath = s.ImagePath is { } path && path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal) ? path : null,
            ImageWidth = s.ImageWidth,
            ImageHeight = s.ImageHeight
        };
    }

    private static bool IsRecord(Entry e) => e.Result.IsSchoolRecord || e.Result.WasSchoolRecord;

    /// <summary>Older seasons only have scoring results, so most marks would count as a PR. The share cards leave those counts out too.</summary>
    private static int PersonalRecords(MeetDetailsViewModel meet, List<Entry> all) =>
        MeetScoreCalculator.IsCompleteEra(meet.Date) ? all.Count(e => e.Result.IsPersonalBest) : 0;

    /// <summary>Until the day of the meet the linked page has no results, only the meet's details.</summary>
    private static string? OfficialLinkText(MeetDetailsViewModel meet, DateTime today) =>
        !Uri.TryCreate(meet.OfficialResultsUrl, UriKind.Absolute, out var url) ? null
        : $"{(meet.Date.Date > today.Date ? "Meet page" : "Official results")} on {url.Host.Replace("www.", "")}";

    private static string Lede(MeetDetailsViewModel meet, List<Entry> all, bool unknown, DateTime today)
    {
        var marks = all.Count(e => e.Result.HasMark);
        if (unknown) return $"{Count(marks, "mark")} from {meet.Date.Year}. Which meet {(marks == 1 ? "it" : "they")} came from isn’t on file.";

        var team = MeetsPageBuilder.TeamResult(meet.TeamResult);
        if (all.Count == 0)
            return team != null ? $"{team}." : meet.Date.Date < today.Date && IsFirstDay(meet.Name) ? "Results are with the final day of the meet."
                : meet.Date.Date >= today.Date ? "Results will be here after the meet." : "No results on file yet.";

        var records = all.Count(IsRecord);
        // The first mark ever in an event is a record, but nothing fell. The home page words it the same way.
        var fell = all.Where(IsRecord).All(e => e.Result.BrokeRecord);
        var topTen = all.Count(e => e.TopTen.HasValue);
        var prs = PersonalRecords(meet, all);

        var lead = records > 0 ? $"{UpperFirst(NumberWord(records))} school record{(records == 1 ? "" : "s")} {(fell ? "fell" : records == 1 ? "was set" : "were set")}"
            : topTen > 0 ? $"{UpperFirst(NumberWord(topTen))} {(topTen == 1 ? "mark is" : "marks are")} in the all-time top 10"
            : null;
        var were = $"{NumberWord(prs)} {(prs == 1 ? "was a personal record" : "were personal records")}";
        var did = lead != null
            ? prs == 0 ? $"{lead}." : records > 0 ? $"{lead}, and {Count(prs, "mark").Replace($"{prs} ", $"{NumberWord(prs)} ")} {(prs == 1 ? "was a personal record" : "were personal records")}." : $"{lead}, and {were}."
            : prs > 0 ? $"{UpperFirst(NumberWord(prs))} personal record{(prs == 1 ? "" : "s")}."
            : team == null ? $"{UpperFirst(Count(all.Count, "result"))} on file." : null;
        return string.Join(" ", new[] { team == null ? null : $"{team}.", did }.Where(s => s != null));
    }

    private static string WhenAndWhere(MeetDetailsViewModel meet)
    {
        var place = MeetsPageBuilder.IsKnownPlace(meet.LocationName) ? $" at {meet.LocationName}" : "";
        var city = MeetsPageBuilder.IsKnownPlace(meet.LocationCity) && !meet.LocationName.Contains(meet.LocationCity, StringComparison.OrdinalIgnoreCase)
            ? $" in {meet.LocationCity}{(meet.LocationState is "" or "OH" ? "" : $", {meet.LocationState}")}" : "";
        var indoors = meet.Environment == Environment.Indoor ? " indoors" : "";
        var where = indoors + place + city;
        return $"{DateLabel(meet.Date, meet.Name)}{(where.Length > 0 ? "," : "")}{where}.{(meet.HandTimed ? " Hand-timed." : "")}";
    }

    /// <summary>
    /// Every school record, then the three highest all-time places, then event wins, then more all-time places, up to five rows.
    /// Records are never cut.
    /// </summary>
    private static List<MeetResultViewModel> Best(List<Entry> all)
    {
        var records = all.Where(IsRecord).OrderByDescending(e => e.Result.IsSchoolRecord).ToList();
        var ranked = all.Except(records).Where(e => e.TopTen.HasValue).OrderBy(e => e.TopTen).ToList();
        var wins = all.Except(records).Except(ranked).Where(e => e is { Place: 1, Result.HasMark: true }).ToList();
        var chosen = records.Concat(ranked.Take(RankedFirst)).Concat(wins).Concat(ranked.Skip(RankedFirst)).Take(Math.Max(BestCount, records.Count)).ToList();

        return records.Concat(ranked).Concat(wins).Where(chosen.Contains).Select(e =>
        {
            var achievement = Record(e) ?? (e.TopTen is { } rank ? $"{Ordinal(rank)} all-time" : null);
            var label = EventLabel(e.Event.EventName, Environment.Outdoor);
            var row = Row(e, $"{e.Team} {LowerFirst(label)}");
            row.Achievement = achievement;
            row.Place = achievement == null ? "Won" : null;
            row.Detail = achievement == null || e.Place is not { } place ? null : place == 1 ? "won" : $"{PlaceWord(place)} place";
            return row;
        }).ToList();
    }

    private static MeetTeamViewModel Team(string key, string title, List<Entry> entries, int opponents)
    {
        var byGroup = entries.ToLookup(GroupKey);
        return new MeetTeamViewModel
        {
            Key = key,
            Title = title,
            Groups = GroupOrder.Select((g, i) => new MeetGroupViewModel
            {
                Title = g.Name,
                PhoneOrder = i,
                IsLeftColumn = g.Left,
                Results = byGroup[g.Key].Select(e => Result(e, opponents)).ToList()
            }).Where(g => g.Results.Count > 0).ToList()
        };
    }

    private static MeetResultViewModel Result(Entry e, int opponents)
    {
        var p = e.Result;
        var name = e.IsRelay ? RosterBuilder.ShortEventName(e.Event.EventName) : EventLabel(e.Event.EventName, Environment.Outdoor);
        var row = Row(e, e.Team == "Mixed" ? $"Mixed {LowerFirst(name)}" : name);
        row.Series = AthletePageBuilder.Series(e.Event.EventName, p.AttemptSeries, p.BarSeries, p.RoundSeries);
        row.SeriesIsAttempts = p.AttemptSeries.HasAttempts;

        // A record is a PR and first all-time, so it says neither. A record since broken still has its place today.
        var notes = new[]
        {
            Record(e),
            p.IsPersonalBest && Record(e) == null ? "PR" : null,
            e.TopTen is { } rank && !p.IsSchoolRecord ? $"{Ordinal(rank)} all-time" : null
        }.Where(n => n != null).ToList();
        row.Achievement = notes.Count == 0 ? null : UpperFirst(string.Join(", ", notes));

        // Against two schools a place only means something with the school's name, even when it's the only place on file.
        if (p.Placings.Count == 1 && (opponents < 2 || p.Placings[0].OpponentSchoolName == null))
        {
            var place = p.Placings[0].Place;
            var final = p.RoundSeries.HasRounds && p.RoundSeries.Rounds[^1] is { Round: 3, IsBest: false };
            row.Place = place == 1 ? row.Achievement == null ? "Won" : "won" : Ordinal(place) + (final ? " in the final" : "");
        }
        else if (p.Placings.Count > 0)
        {
            row.Detail = p.Placings.Count >= opponents && p.Placings.All(x => x.Place == 1) ? "won against everyone"
                : string.Join(", ", p.Placings.Select(x => $"{Ordinal(x.Place)} against {x.OpponentSchoolName ?? "the other team"}"));
        }

        // Only the place is known, so it stands where the mark would be.
        if (p.ResultStatus == ResultStatus.NotOnFile && row.Place != null)
        {
            row.Mark = row.Place;
            row.Place = NotOnFile(e.Event.EventName, e.Event.IsFieldEvent);
        }

        if (p.YardNote != null) row.Detail = row.Detail == null ? p.YardNote : $"{row.Detail}, {p.YardNote}";
        return row;
    }

    private static MeetResultViewModel Row(Entry e, string eventName) => new()
    {
        PerformanceId = e.Result.PerformanceId,
        IsRecord = IsRecord(e),
        IsPersonalRecord = e.Result.IsPersonalBest,
        People = People(e),
        Event = eventName,
        EventHref = EventHref(e.Event.EventKey),
        Mark = e.Result.HasMark ? e.Result.Performance : e.Result.ResultStatus switch
        {
            ResultStatus.NoMark => "No mark",
            ResultStatus.NoHeight => "No height",
            ResultStatus.NotOnFile => NotOnFile(e.Event.EventName, e.Event.IsFieldEvent),
            _ => e.Result.ResultStatus.Description()
        },
        HasMark = e.Result.HasMark
    };

    private static List<MeetPersonViewModel> People(Entry e)
    {
        var slugs = new SlugHelper();
        var names = (e.Result.AthleteName ?? "").Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var shown = e.IsRelay ? LastNames(names) : names.ToList();
        return names.Select((n, i) => new MeetPersonViewModel(shown[i], slugs.GenerateSlug(n))).ToList();
    }

    private static string? Record(Entry e) => e.Result.IsSchoolRecord ? "School record" : e.Result.WasSchoolRecord ? "School record then" : null;

    private static string GroupKey(Entry e) => e.IsFieldRelay ? "field-relays" : e.IsRelay ? "relays" : e.Event.EventCategory switch
    {
        EventCategory.Sprints => "sprints",
        EventCategory.Distance => "distance",
        EventCategory.Hurdles => "hurdles",
        EventCategory.Jumps => "jumps",
        EventCategory.Throws => "throws",
        _ => "relays"
    };

    private static string? SeriesNote(List<Entry> all)
    {
        var attempts = all.Any(e => e.Result.AttemptSeries.HasAttempts);
        var bars = all.Any(e => e.Result.BarSeries.HasBars);
        var rounds = all.Any(e => e.Result.RoundSeries.HasRounds);
        var kinds = new[] { attempts ? "series" : null, bars ? "heights" : null, rounds ? "earlier rounds" : null }.OfType<string>().ToList();
        if (kinds.Count == 0) return null;
        var unrecorded = all.Any(e => e.Result.AttemptSeries.Attempts.Any(a => !a.IsFoul && !a.IsValid));
        return $"{UpperFirst(JoinNames(kinds))} are shown where they’re on file. The mark that counts is highlighted." +
               (unrecorded ? " A dash is an attempt whose mark wasn’t recorded." : "");
    }

    private static MeetStrengthViewModel? Strength(MeetScoreViewModel? score)
    {
        if (score is null) return null;
        static string N(double? value) => Math.Round(value ?? 0).ToString("0", CultureInfo.InvariantCulture);
        var asExpected = score.Improvement switch { > 55 => "more than you’d expect", < 45 => "fewer than you’d expect", _ => "about as many as you’d expect" };
        List<string> text = score.Basis switch
        {
            MeetScoreBasis.PeakOnly =>
            [
                "MeetScore compares every mark with every Cloverleaf mark on file. This one is the average of the five best marks.",
                "Before the 2020–21 season only scoring results are on file, so it can’t be compared with newer meets."
            ],
            MeetScoreBasis.ImprovementOnly =>
            [
                $"This was a JV meet, so MeetScore only looks at how many people improved: {asExpected}. 50 is the usual.",
                "It can’t be compared with varsity meets."
            ],
            _ =>
            [
                $"MeetScore compares every mark with every Cloverleaf mark on file. It’s made of three parts: the five best marks ({N(score.Peak)}), how deep the team was ({N(score.Depth)}), and how many people improved ({N(score.Improvement)}, {asExpected}).",
                "The five best marks count for 45%, improvement for 30%, and depth for 25%."
            ]
        };
        return new MeetStrengthViewModel { Score = (int)Math.Round(score.Score), Explanation = text };
    }
}
