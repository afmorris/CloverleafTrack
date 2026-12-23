using System.Globalization;
using System.Text.RegularExpressions;
using CloverleafTrack.ViewModels.Athletes;
using CloverleafTrack.ViewModels.Shared;
using Slugify;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>
/// The rules behind the athlete page: which marks lead, how events and relays are listed, one dot per meet on the chart. Relays
/// count as much as individual events everywhere. Pure, so the rules are tested without a database.
/// </summary>
public static partial class AthletePageBuilder
{
    private const int HeroMarks = 3;
    private const int MedianNeedsMarks = 10;

    public static AthletePageViewModel Build(AthleteDetailsViewModel details)
    {
        var events = details.Seasons
            .SelectMany(s => s.EventGroups)
            .GroupBy(g => g.EventId)
            .Select(g => new EventHistory(g.First(), g.SelectMany(x => x.Performances).ToList()))
            .OrderByDescending(e => e.MeetCount)
            .ThenBy(e => e.Group.EventSortOrder)
            .ToList();
        var meetCounts = events.ToDictionary(e => e.Group.EventId, e => e.MeetCount);
        var hero = HeroRecords(details.PersonalRecords, meetCounts);
        var season = details.Seasons.FirstOrDefault();

        return new AthletePageViewModel
        {
            Details = details,
            Lede = Lede(details, hero),
            Hero = hero.Select(r => new AthleteHeroStatViewModel
                {
                    Value = Primes(r.Performance),
                    Label = LowerFirst(EventLabel(r.EventName, r.Environment)) + (r.IsSchoolRecord ? ", school record" : ""),
                    IsSchoolRecord = r.IsSchoolRecord
                })
                .Append(new AthleteHeroStatViewModel
                {
                    Value = details.TotalPRs.ToString(CultureInfo.InvariantCulture),
                    Label = details.TotalPRs == 1 ? "personal record" : "personal records"
                })
                .ToList(),
            Events = events.Select(e => BuildEvent(e, details)).ToList(),
            Bests = BuildBests(details, meetCounts),
            SeasonName = season?.SeasonName,
            SeasonMeets = season == null ? [] : BuildMeets(season, details)
        };
    }

    /// <summary>School records first, then the events the athlete does most. An event counts once, indoors or outdoors.</summary>
    private static List<PersonalRecordViewModel> HeroRecords(IEnumerable<PersonalRecordViewModel> records, Dictionary<int, int> meetCounts) => records
        .OrderByDescending(r => r.IsSchoolRecord)
        .ThenByDescending(r => meetCounts.GetValueOrDefault(r.EventId))
        .ThenByDescending(r => r.Percentile ?? 0)
        .DistinctBy(r => r.EventName)
        .Take(HeroMarks)
        .ToList();

    private static string Lede(AthleteDetailsViewModel details, List<PersonalRecordViewModel> hero)
    {
        var onTeam = !details.Class.EndsWith("Graduate", StringComparison.Ordinal);
        var who = onTeam ? $"{details.Class}, class of {details.GraduationYear}." : $"Class of {details.GraduationYear}.";
        var records = details.PersonalRecords.Where(r => r.IsSchoolRecord)
            .OrderBy(r => r.IsRelay).Select(r => LowerFirst(EventLabel(r.EventName, r.Environment))).ToList();
        if (records.Count is > 0 and <= 3)
            return $"{who} Holds the school record in the {JoinNames(records)}.";
        if (records.Count > 3)
            return $"{who} Holds {records.Count} school records.";
        if (hero.Count == 0) return who;
        var names = hero.Select(r => LowerFirst(EventLabel(r.EventName, Environment.Outdoor))).ToList();
        return $"{who} {(onTeam ? "Competes" : "Competed")} in the {JoinNames(names)}.";
    }

    private static AthleteEventViewModel BuildEvent(EventHistory history, AthleteDetailsViewModel details)
    {
        var group = history.Group;
        var field = group.IsFieldEvent;
        var best = history.Best;
        var results = history.Meets.Select(m => Result(group, m, details, best)).ToList();
        var marks = history.Meets
            .Where(m => m.Top.RawValue.HasValue)
            .OrderBy(m => m.Top.Date)
            .Select(m => new ProgressMark(m.Top.Date, m.Top.RawValue!.Value, Primes(m.Top.Performance), YearLabel(details.GraduationYear, m.Top.Date)))
            .ToList();
        var median = !group.IsRelay && group.EventMarkCount >= MedianNeedsMarks ? group.MedianValue : null;

        return new AthleteEventViewModel
        {
            EventId = group.EventId,
            EventKey = group.EventKey,
            Label = ShortLabel(group.EventName, group.Environment),
            IsFieldEvent = field,
            Best = best.HasValue ? results.First(r => r.IsBest).Mark : null,
            Results = results,
            WideChart = marks.Count < 2 ? null : ProgressChartBuilder.Build(marks, field, median, 884, 154),
            NarrowChart = marks.Count < 2 ? null : ProgressChartBuilder.Build(marks, field, median, 326, 162)
        };
    }

    private static AthleteResultViewModel Result(EventPerformanceGroupViewModel group, MeetMarks meet, AthleteDetailsViewModel details, double? best)
    {
        var top = meet.Top;
        var series = Series(top);
        return new AthleteResultViewModel
        {
            EventLabel = RosterBuilder.ShortEventName(group.EventName),
            Mark = Primes(top.Performance),
            NoMarkReason = top.HasMark ? null : top.ResultDescription,
            IsBest = best.HasValue && top.RawValue.Equals(best) && meet.IsFirstBest,
            IsSchoolRecord = top.IsSchoolRecord,
            Date = top.Date,
            MeetName = MeetLabel(top.MeetName),
            MeetSlug = new SlugHelper().GenerateSlug(top.MeetName),
            Teammates = top.RelayMembers.Select(n => n.Trim())
                .Where(n => !n.Equals(details.FullName, StringComparison.OrdinalIgnoreCase))
                .Select(n => new AthleteTeammateViewModel { Name = n, Slug = new SlugHelper().GenerateSlug(n) }).ToList(),
            Series = series,
            SeriesIsAttempts = top.AttemptSeries.HasAttempts
        };
    }

    private static List<SeriesItemViewModel> Series(IndividualPerformanceViewModel p)
    {
        if (p.AttemptSeries.HasAttempts)
            return p.AttemptSeries.Attempts.Select(a => new SeriesItemViewModel
            {
                Text = a.IsFoul ? "Foul" : a.IsValid ? Inches(a.DistanceInches!.Value) : "–",
                IsBest = a.IsBest,
                IsUnrecorded = !a.IsFoul && !a.IsValid
            }).ToList();
        if (p.BarSeries.HasBars)
            return p.BarSeries.Bars.Select(b => new SeriesItemViewModel { Text = $"{Inches(b.HeightInches)} {b.Outcome}", IsBest = b.IsBest }).ToList();
        if (p.RoundSeries.HasRounds)
            return p.RoundSeries.Rounds.Select(r => new SeriesItemViewModel { Text = $"{r.Label} {Time(r.TimeSeconds)}", IsBest = r.IsBest }).ToList();
        return [];
    }

    /// <summary>Someone who both runs and throws gets a list for each; everyone else gets individual bests and relays.</summary>
    private static List<AthleteBestsViewModel> BuildBests(AthleteDetailsViewModel details, Dictionary<int, int> meetCounts)
    {
        var records = details.PersonalRecords;
        List<AthleteBestViewModel> Rows(IEnumerable<PersonalRecordViewModel> source) => source
            .OrderByDescending(r => r.IsSchoolRecord)
            .ThenBy(r => r.AllTimeRank ?? int.MaxValue)
            .ThenByDescending(r => meetCounts.GetValueOrDefault(r.EventId))
            .ThenBy(r => r.EventSortOrder)
            .Select(r => Best(r, details)).ToList();

        var kinds = records.GroupBy(Kind).OrderByDescending(g => g.Sum(r => meetCounts.GetValueOrDefault(r.EventId))).ToList();
        if (kinds.Count > 1)
            return kinds.Select(g => new AthleteBestsViewModel
            {
                Title = g.Key,
                Subtitle = (g.Key == "Running" ? "Best times" : "Best marks") +
                           (g.All(r => r.IsRelay) ? ", with teammates." : g.Any(r => r.IsRelay) ? ", alone and with teammates." : "."),
                Rows = Rows(g)
            }).ToList();

        return new[]
            {
                new AthleteBestsViewModel { Title = "Personal bests", Subtitle = "Individual events.", Rows = Rows(records.Where(r => !r.IsRelay)) },
                new AthleteBestsViewModel { Title = "Relays", Subtitle = "With teammates.", Rows = Rows(records.Where(r => r.IsRelay)) }
            }
            .Where(b => b.Rows.Count > 0).ToList();
    }

    private static AthleteBestViewModel Best(PersonalRecordViewModel r, AthleteDetailsViewModel details)
    {
        var date = r.Date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        var (note, achievement) = r switch
        {
            { IsSchoolRecord: true } => ("School record", true),
            { AllTimeRank: <= 10 } => ($"{Ordinal(r.AllTimeRank!.Value)} all-time", true),
            { Percentile: >= 70 } => ($"Top {Math.Max(1, 100 - r.Percentile!.Value)}%", true),
            { IsRelay: true } => (date, false),
            _ => ((string?)null, false)
        };
        var teammates = TeammateNames(r.RelayMembers, details);

        return new AthleteBestViewModel
        {
            EventKey = r.EventKey,
            Name = EventLabel(r.EventName, r.Environment, suffix: true),
            Detail = teammates.Count > 0 ? $"With {JoinNames(teammates)}{(achievement ? $", {date}" : "")}" : $"{date}, {MeetLabel(r.MeetName)}",
            Mark = Primes(r.Performance),
            Note = note,
            NoteIsAchievement = achievement
        };
    }

    private static List<AthleteMeetViewModel> BuildMeets(SeasonPerformanceViewModel season, AthleteDetailsViewModel details)
    {
        // "Best" means the career best, so it has to come from every season, not just this one.
        var bests = details.Seasons.SelectMany(s => s.EventGroups).GroupBy(g => g.EventId)
            .ToDictionary(g => g.Key, g => new EventHistory(g.First(), g.SelectMany(x => x.Performances).ToList()));

        return season.EventGroups
            .SelectMany(g => new EventHistory(g, g.Performances).Meets.Select(m => (Group: g, Meet: m)))
            .GroupBy(x => (x.Meet.Top.Date.Date, x.Meet.Top.MeetName))
            .OrderByDescending(m => m.Key.Date)
            .Select(m => new AthleteMeetViewModel
            {
                Name = MeetLabel(m.Key.MeetName),
                Slug = new SlugHelper().GenerateSlug(m.Key.MeetName),
                Date = m.Key.Date,
                IsIndoor = m.First().Group.Environment == Environment.Indoor,
                Marks = m.OrderBy(x => x.Group.IsRelay).ThenBy(x => x.Group.EventSortOrder)
                    .Select(x =>
                    {
                        var career = bests[x.Group.EventId];
                        var same = career.Meets.First(c => c.Top.Date.Date == m.Key.Date && c.Top.MeetName == m.Key.MeetName);
                        return Result(x.Group, same, details, career.Best);
                    }).ToList()
            }).ToList();
    }

    private static string Kind(PersonalRecordViewModel r)
    {
        if (!r.Performance.Contains('\'')) return "Running";
        return r.EventName.Contains("jump", StringComparison.OrdinalIgnoreCase) || r.EventName.Contains("vault", StringComparison.OrdinalIgnoreCase)
            ? "Jumping" : "Throwing";
    }

    /// <summary>Last names, with an initial when two people in the relay share one.</summary>
    internal static List<string> TeammateNames(IEnumerable<string> members, AthleteDetailsViewModel details)
    {
        var all = members.Select(m => m.Trim()).Where(m => m.Length > 0).ToList();
        static string Last(string name) => name.Contains(' ') ? name[(name.IndexOf(' ') + 1)..] : name;
        return all.Where(m => !m.Equals(details.FullName, StringComparison.OrdinalIgnoreCase))
            .Select(m => all.Count(o => Last(o).Equals(Last(m), StringComparison.OrdinalIgnoreCase)) > 1 ? $"{m[0]}. {Last(m)}" : Last(m))
            .ToList();
    }

    private static string YearLabel(int graduationYear, DateTime date) =>
        ClassYearCalculator.GetClassAtTimeOfPerformance(graduationYear, date) ?? date.Year.ToString(CultureInfo.InvariantCulture);

    /// <summary>"4x200M Relay" indoors to "Indoor 4x200M relay", or "4x200M relay, indoor" with <paramref name="suffix"/>.</summary>
    internal static string EventLabel(string name, Environment environment, bool suffix = false)
    {
        var lowered = CapitalisedWord().Replace(name.Trim(), m => m.Value.ToLowerInvariant());
        if (lowered.EndsWith("medley", StringComparison.Ordinal)) lowered += " relay";
        var sentence = UpperFirst(lowered);
        if (environment != Environment.Indoor) return sentence;
        return suffix ? $"{sentence}, indoor" : $"Indoor {LowerFirst(sentence)}";
    }

    private static string ShortLabel(string name, Environment environment) =>
        RosterBuilder.ShortEventName(name) + (environment == Environment.Indoor ? ", indoor" : "");

    /// <summary>The page always shows the date, so the year in front of a meet's name says nothing. Links still use the full name.</summary>
    internal static string MeetLabel(string name) => LeadingYear().Replace(name, "");

    internal static string Primes(string mark) => mark.Replace('\'', '′').Replace('"', '″');

    internal static string JoinNames(IReadOnlyList<string> names) =>
        names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";

    private static string Inches(double inches) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Floor(inches / 12):0}′ {inches % 12:0.##}″");

    private static string Time(double seconds) => seconds >= 60
        ? string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 60)}:{seconds % 60:00.00}")
        : string.Create(CultureInfo.InvariantCulture, $"{seconds:0.00}");

    private static string Ordinal(int n) => n + (n % 100 is >= 11 and <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    private static string UpperFirst(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    private static string LowerFirst(string s) => s.Length > 1 && char.IsLower(s[1]) ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    [GeneratedRegex(@"^(19|20)\d\d\s+")]
    private static partial Regex LeadingYear();

    [GeneratedRegex("[A-Z](?=[a-z])")]
    private static partial Regex CapitalisedWord();

    /// <summary>The marks from one meet in one event, best first.</summary>
    private sealed record MeetMarks(IndividualPerformanceViewModel Top, bool IsFirstBest);

    /// <summary>Everything in one event, folded to one result per meet, newest first.</summary>
    private sealed class EventHistory
    {
        public EventHistory(EventPerformanceGroupViewModel group, List<IndividualPerformanceViewModel> performances)
        {
            Group = group;
            var tops = performances
                .GroupBy(p => (p.Date.Date, p.MeetName))
                .Select(m => m.OrderBy(p => p.RawValue is null).ThenBy(p => group.IsFieldEvent ? -p.RawValue : p.RawValue).First())
                .OrderByDescending(p => p.Date)
                .ToList();
            var values = tops.Where(p => p.RawValue.HasValue).Select(p => p.RawValue!.Value).ToList();
            Best = values.Count == 0 ? null : group.IsFieldEvent ? values.Max() : values.Min();
            // An equalled best is marked once, at the meet where it was first set.
            var first = tops.LastOrDefault(p => Best.HasValue && p.RawValue.Equals(Best));
            Meets = tops.Select(p => new MeetMarks(p, ReferenceEquals(p, first))).ToList();
        }

        public EventPerformanceGroupViewModel Group { get; }
        public List<MeetMarks> Meets { get; }
        public double? Best { get; }
        public int MeetCount => Meets.Count;
    }
}
