using System.Globalization;
using System.Text.RegularExpressions;
using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Leaderboard;
using Slugify;
using static CloverleafTrack.Services.PageText;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>What the event page is built from. Marks are every mark on file, best first; the relay lists are empty for individual events.</summary>
public record EventPageData(List<LeaderboardPerformanceDto> Marks)
{
    public List<RelayMemberDto> Members { get; init; } = [];
    /// <summary>Individual marks of everyone in the current and previous record relays.</summary>
    public List<IndividualMarkDto> MemberMarks { get; init; } = [];
    /// <summary>The top mark in every event, to link relays of the same kind.</summary>
    public List<LeaderboardDto> Records { get; init; } = [];
    public int? CurrentSeasonId { get; init; }
    /// <summary>The year the current season ends in, which decides who is a senior now.</summary>
    public int CurrentSeasonYear { get; init; }
}

/// <summary>The rules behind the event page, for individual events, relays and field event relays. Pure, so they are tested without a database.</summary>
public static partial class EventPageBuilder
{
    private const int TopCount = 10;

    public static EventPageViewModel Build(EventPageData data)
    {
        var first = data.Marks[0];
        var isField = data.Marks.Any(m => m.DistanceInches.HasValue);
        var isRelay = data.Marks.Any(m => m.AthleteId is null);
        var members = data.Members.ToLookup(m => m.PerformanceId);
        var who = new Dictionary<string, int>();
        var marks = data.Marks
            .Where(m => (isField ? m.DistanceInches : m.TimeSeconds).HasValue)
            .Select(m => new Entry(m, isField, isRelay ? members[m.PerformanceId].ToList() : [], who))
            .ToList();
        var ctx = new Context(data, first, isField, isRelay, marks);

        var falls = RecordFalls(ctx);
        var record = falls[^1];
        var previous = falls.Count > 1 ? falls[^2] : null;
        var listsAll = marks.Count <= TopCount;

        var page = new EventPageViewModel
        {
            EventName = first.EventName,
            EventKey = first.EventKey,
            Gender = first.Gender,
            Environment = first.Environment,
            IsRelay = isRelay,
            IsYardRace = ctx.IsYard,
            Title = Title(first),
            Lede = Lede(ctx, falls),
            Record = Record(record),
            Previous = previous == null ? null : Record(previous),
            History = falls.Count < 3 ? null : History(ctx, falls),
            Top = listsAll ? EveryMark(ctx) : Top(ctx)
        };
        if (page.Previous != null && falls.Count == 2) page.Previous.Note = ctx.IsYard ? "The first time on file" : "The first record on file";

        if (isRelay)
        {
            AddMembers(page, ctx, record);
            AddSums(page, ctx, record, previous);
            page.Related = Related(ctx);
            if (!listsAll) page.Together = Together(ctx, record);
        }

        page.Related ??= OtherDistance(ctx);

        if (!listsAll)
        {
            page.All = All(ctx);
            page.AllTitle = $"All {marks.Count:N0} {(isField ? "marks" : "races")} on file";
            page.BestPerLabel = $"Best per {ctx.Unit}";
        }

        return page;
    }

    /// <summary>Everyone in the current and previous record relays: the only people whose own marks the page needs.</summary>
    public static List<int> RecordAthletes(List<LeaderboardPerformanceDto> marks, List<RelayMemberDto> members)
    {
        var isField = marks.Any(m => m.DistanceInches.HasValue);
        var ctx = new Context(new EventPageData(marks), marks[0], isField, true,
            marks.Where(m => (isField ? m.DistanceInches : m.TimeSeconds).HasValue).Select(m => new Entry(m, isField, [], [])).ToList());
        var ids = RecordFalls(ctx).TakeLast(2).Select(f => f.Dto.PerformanceId).ToHashSet();
        return members.Where(m => ids.Contains(m.PerformanceId)).Select(m => m.AthleteId).Distinct().ToList();
    }

    private static string Title(LeaderboardPerformanceDto e)
    {
        var label = EventLabel(e.EventName, e.Environment);
        return e.Gender == Gender.Mixed ? label : $"{(e.Gender == Gender.Male ? "Boys" : "Girls")} {LowerFirst(label)}";
    }

    /// <summary>Every mark that was the best so far on the day, oldest first. An equalled record is not a new one.</summary>
    private static List<Entry> RecordFalls(Context ctx)
    {
        var falls = new List<Entry>();
        foreach (var mark in ctx.Marks.OrderBy(m => m.Dto.MeetDate.Date).ThenBy(m => ctx.IsField ? -m.Value : m.Value))
            if (falls.Count == 0 || ctx.IsBetter(mark.Value, falls[^1].Value))
                falls.Add(mark);
        return falls;
    }

    private static string Lede(Context ctx, List<Entry> falls)
    {
        var record = falls[^1];
        if (ctx.IsYard)
            return (ctx.IsRelay ? $"The best time on file is from {record.Year}." : $"{record.FullNames[0]} has the best time on file, from {record.Year}.") +
                   $" {YardRaces.Explanation(ctx.First.EventName)}";
        if (ctx.Marks.Count == 1) return $"One mark on file, from {record.Year}.";
        if (falls.Count == 1)
            return ctx.IsRelay ? $"The first mark on file, from {record.Year}, is still the record." : $"{record.FullNames[0]} holds the record, set in {record.Year}.";

        var previous = falls[^2];
        var stood = record.Year - previous.Year;
        if (ctx.IsRelay)
        {
            var than = stood >= 2 ? $"a record that had stood for {NumberWord(stood)} years"
                : stood == 1 ? $"the record from {previous.Year}"
                : IsUnknownMeet(previous.Dto.MeetName) ? $"the record from earlier in {previous.Year}"
                : $"the record set on {previous.Dto.MeetDate.ToString("MMMM d", CultureInfo.InvariantCulture)}";
            return $"{ctx.Gap(record, previous)} {ctx.Better} than {than}.";
        }

        var times = falls.AsEnumerable().Reverse().TakeWhile(f => f.Who == record.Who).Count();
        if (times > 1) return $"{record.FullNames[0]} holds the record, and has set it {(times == 2 ? "twice" : $"{NumberWord(times)} times")}.";
        return $"{record.FullNames[0]} holds the record." + (stood >= 2 ? $" The one before it stood for {NumberWord(stood)} years." : "");
    }

    private static EventRecordViewModel Record(Entry e) => new()
    {
        Mark = e.Mark,
        Holders = e.FullNames,
        HolderLine = string.Join(", ", e.FullNames.Count <= 2 ? e.FullNames : e.ShortNames),
        When = DateAndMeet(e.Dto.MeetDate, e.Dto.MeetName),
        Year = e.Year,
        YardNote = e.YardNote
    };

    private static EventListViewModel History(Context ctx, List<Entry> falls) => new()
    {
        Title = ctx.IsYard ? "How the best time fell" : "How the record fell",
        Note = $"{(ctx.IsYard ? "Beaten" : "Broken")} {(falls.Count == 3 ? "twice" : $"{NumberWord(falls.Count - 1)} times")} since {falls[0].Year}.",
        Rows = falls.Select((f, i) => new EventRowViewModel
        {
            Href = f.MeetHref,
            Name = f.Name,
            Detail = DateAndMeet(f.Dto.MeetDate, f.Dto.MeetName),
            Mark = f.Mark,
            Note = i == 0 ? "First on file" : $"{ctx.Gap(f, falls[i - 1])} {ctx.Better}"
        }).Reverse().ToList()
    };

    private static EventListViewModel Top(Context ctx)
    {
        var bests = ctx.Marks.GroupBy(m => m.Who).Select(g => g.First()).ToList();
        var full = bests.Count >= TopCount;
        return new EventListViewModel
        {
            Title = full ? $"{UpperFirst(ctx.Best)} ten{(ctx.IsRelay ? $" {ctx.Unit}s" : "")}" : $"Each {ctx.Unit}’s best",
            Note = full ? $"Each {ctx.Unit}’s best {(ctx.IsField ? "mark" : "race")}." : null,
            Rows = bests.Take(TopCount).Select(m => new EventRowViewModel
            {
                Href = ctx.IsRelay ? m.MeetHref : m.AthleteHref,
                Rank = Rank(bests, m),
                Name = m.Name,
                OnTeamNow = !ctx.IsRelay && ctx.OnTeam(m.Dto.IsActive, m.Dto.GraduationYear),
                Detail = $"{(m.Class == null ? "" : $"{m.Class}, ")}{m.Year}" +
                         (m.Value.Equals(bests[0].Value) ? "" : $". {ctx.Gap(m, bests[0])} back"),
                Mark = m.Mark,
                Note = m.YardNote
            }).ToList()
        };
    }

    /// <summary>With this few marks, a "fastest ten" would only repeat the full list, so there is just the full list.</summary>
    private static EventListViewModel EveryMark(Context ctx) => new()
    {
        Title = "Every mark on file",
        Rows = ctx.Marks.Select(m => new EventRowViewModel
        {
            Href = ctx.IsRelay ? m.MeetHref : m.AthleteHref,
            Rank = Rank(ctx.Marks, m),
            Name = m.Name,
            OnTeamNow = !ctx.IsRelay && ctx.OnTeam(m.Dto.IsActive, m.Dto.GraduationYear),
            Detail = DateAndMeet(m.Dto.MeetDate, m.Dto.MeetName),
            Mark = m.Mark,
            Note = m.YardNote
        }).ToList()
    };

    private static EventListViewModel? Together(Context ctx, Entry record)
    {
        var together = ctx.Marks.Where(m => m.Who == record.Who).OrderByDescending(m => m.Dto.MeetDate).ToList();
        if (together.Count < 2) return null;
        var oneSeason = together.All(m => m.Dto.SeasonId == record.Dto.SeasonId);
        return new EventListViewModel
        {
            Title = !oneSeason ? "Every time together" : ctx.First.Environment == Environment.Indoor ? "One winter together" : "One spring together",
            Note = $"{UpperFirst(NumberWord(together.Count))} {(ctx.IsField ? "marks" : "races")}, from {ctx.Marks.Last(m => m.Who == record.Who).Mark} to {record.Mark}.",
            Rows = together.Select(m => new EventRowViewModel
            {
                Href = m.MeetHref,
                Name = MeetLabel(m.Dto.MeetName),
                Detail = oneSeason ? m.Dto.MeetDate.ToString("MMMM d", CultureInfo.InvariantCulture) : DateLabel(m.Dto.MeetDate, m.Dto.MeetName),
                Mark = m.Mark
            }).ToList()
        };
    }

    private static void AddMembers(EventPageViewModel page, Context ctx, Entry record)
    {
        var people = record.Members;
        if (people.Count == 0) return;
        var active = people.Count(p => ctx.OnTeam(p.IsActive, p.GraduationYear));
        page.MembersTitle = $"The {NumberWord(people.Count)}";
        page.MembersNote = active == 0 ? null
            : active == people.Count ? (active == 2 ? "Both are on the team now." : "All of them are on the team now.")
            : $"{UpperFirst(NumberWord(active))} of them {(active == 1 ? "is" : "are")} on the team now.";
        page.Members = people.Select(p =>
        {
            var best = MemberBest(ctx, p.AthleteId);
            var now = ctx.OnTeam(p.IsActive, p.GraduationYear)
                ? ClassYearCalculator.GetClassAtTimeOfPerformance(p.GraduationYear, new DateTime(ctx.Data.CurrentSeasonYear, 5, 1)) : null;
            return new RelayMemberViewModel
            {
                Name = $"{p.FirstName} {p.LastName}",
                Slug = Slug($"{p.FirstName}-{p.LastName}"),
                Status = now == null ? $"Class of {p.GraduationYear}{(p.GraduationYearIsEstimate ? " (estimated)" : "")}"
                    : record.Dto.SeasonId == ctx.Data.CurrentSeasonId ? now : $"Back as a {now.ToLowerInvariant()}",
                Mark = best == null ? null : FormatMark(best.TimeSeconds, best.DistanceInches, best.EventName),
                MarkLabel = best == null ? null : $"{EventLabel(best.EventName, best.Environment)} best",
                Rank = best?.AllTimeRank is { } rank and <= 10 ? rank == 1 ? "school record" : $"{Ordinal(rank)} all-time" : null
            };
        }).ToList();
    }

    /// <summary>
    /// The athlete's best in the relay's own event (400M for a 4x400M). Without one, their strongest event of the same kind, by
    /// percentile, so a sprinter is not introduced by a shot put.
    /// </summary>
    private static IndividualMarkDto? MemberBest(Context ctx, int athleteId)
    {
        var bests = ctx.Data.MemberMarks.Where(m => m.AthleteId == athleteId && (m.TimeSeconds ?? m.DistanceInches).HasValue)
            .GroupBy(m => (m.EventName, m.Environment))
            .Select(g => g.OrderBy(m => m.TimeSeconds ?? -m.DistanceInches).First())
            .ToList();
        var leg = LegEvent(ctx.First.EventName);
        return bests.Where(b => b.EventName.Equals(leg, StringComparison.OrdinalIgnoreCase))
                   .OrderByDescending(b => b.Environment == ctx.First.Environment).FirstOrDefault()
               ?? bests.OrderByDescending(b => b.DistanceInches.HasValue == ctx.IsField).ThenByDescending(b => b.Percentile ?? 0).FirstOrDefault();
    }

    /// <summary>What one person does in the relay: "4x400M Relay" is the 400M, "2-Person Triple Jump Relay" the triple jump. Null for medleys.</summary>
    private static string? LegEvent(string relay)
    {
        if (relay.Contains("Weight", StringComparison.OrdinalIgnoreCase)) return "Shot Put";
        if (MultiPerson().Match(relay) is { Success: true } field) return field.Groups[1].Value;
        if (Legs().Match(relay) is not { Success: true } legs || relay.Contains("Steeple", StringComparison.OrdinalIgnoreCase)) return null;
        if (relay.Contains("Yard", StringComparison.OrdinalIgnoreCase)) return $"{legs.Groups[1].Value}s";
        return legs.Groups[1].Value + (relay.Contains("Hurdles", StringComparison.OrdinalIgnoreCase) ? " Hurdles" : "");
    }

    /// <summary>
    /// Only the total is stored, so the parts are each person's own mark in that event at the same meet. If one is missing, or they
    /// do not add up to the total, nothing is shown rather than a guess.
    /// </summary>
    private static void AddSums(EventPageViewModel page, Context ctx, Entry record, Entry? previous)
    {
        if (MultiPerson().Match(ctx.First.EventName) is not { Success: true } match) return;
        var leg = match.Groups[1].Value;
        RelaySumViewModel? Sum(Entry relay)
        {
            var names = relay.ShortNames;
            var legs = relay.Members.Select((p, i) => (Name: names[i], Inches: ctx.Data.MemberMarks
                .Where(m => m.AthleteId == p.AthleteId && m.MeetId == relay.Dto.MeetId && m.Environment == relay.Dto.Environment &&
                            m.EventName.Equals(leg, StringComparison.OrdinalIgnoreCase))
                .Max(m => m.DistanceInches))).ToList();
            if (legs.Count < 2 || legs.Any(l => l.Inches is null) || Math.Abs(legs.Sum(l => l.Inches!.Value) - relay.Value) > .26) return null;
            return new RelaySumViewModel
            {
                Year = relay.Year,
                Total = relay.Mark,
                IsRecord = ReferenceEquals(relay, record),
                Width = relay.Value / record.Value * 100,
                Legs = legs.Select(l => new RelayLegViewModel(l.Name, Distance(l.Inches!.Value), l.Inches!.Value)).ToList()
            };
        }

        if (Sum(record) is not { } top) return;
        page.AddsUp = previous != null && Sum(previous) is { } before ? [top, before] : [top];
        var person = leg.Contains("Jump", StringComparison.OrdinalIgnoreCase) ? "jumper" : leg.Contains("Vault", StringComparison.OrdinalIgnoreCase) ? "vaulter" : "thrower";
        page.AddsUpNote = $"Each {person}’s best that day, added together.";
    }

    private static EventListViewModel? Related(Context ctx)
    {
        if (MultiPerson().Match(ctx.First.EventName) is not { Success: true } match) return null;
        var kind = match.Groups[1].Value;
        var rows = ctx.Data.Records
            .Where(r => r.PerformanceId > 0 && r.EventKey != ctx.First.EventKey && MultiPerson().Match(r.EventName) is { Success: true } m && m.Groups[1].Value == kind)
            .OrderByDescending(r => r.Gender == ctx.First.Gender).ThenBy(r => r.EventName)
            .Select(r => new EventRowViewModel
            {
                Href = EventHref(r.EventKey),
                Name = $"{(r.Gender == Gender.Male ? "Boys" : r.Gender == Gender.Female ? "Girls" : "Mixed")} {r.EventName[..r.EventName.IndexOf(' ')].ToLowerInvariant()}",
                Detail = string.Join(", ", LastNames((r.RelayName ?? "").Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))),
                Mark = FormatMark(r.TimeSeconds, r.DistanceInches),
                Note = r.MeetDate.Year.ToString(CultureInfo.InvariantCulture)
            }).ToList();
        return rows.Count == 0 ? null : new EventListViewModel { Title = $"Other {kind.ToLowerInvariant()} relays", Note = "The school record in each.", Rows = rows };
    }

    /// <summary>A race in yards and the metric race that replaced it link to each other.</summary>
    private static EventListViewModel? OtherDistance(Context ctx)
    {
        var name = ctx.IsYard ? YardRaces.Metric(ctx.First.EventName) : YardRaces.YardsFor(ctx.First.EventName);
        var other = name == null ? null : ctx.Data.Records.FirstOrDefault(r => r.TimeSeconds.HasValue && r.Gender == ctx.First.Gender &&
            r.Environment == ctx.First.Environment && r.EventName.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (other == null) return null;
        return new EventListViewModel
        {
            Title = ctx.IsYard ? "The race that replaced it" : "Before 1980, in yards",
            Note = ctx.IsYard ? "Its school record." : "The best time on file.",
            Rows =
            [
                new EventRowViewModel
                {
                    Href = EventHref(other.EventKey),
                    Name = TeamEventLabel(other.Gender, other.EventName, other.Environment),
                    Detail = other.AthleteId > 0 ? $"{other.AthleteFirstName} {other.AthleteLastName}"
                        : string.Join(", ", LastNames((other.RelayName ?? "").Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))),
                    Mark = YardRaces.Time(other.EventName, other.TimeSeconds!.Value),
                    Note = other.MeetDate.Year.ToString(CultureInfo.InvariantCulture)
                }
            ]
        };
    }

    private static List<EventMarkViewModel> All(Context ctx) => ctx.Marks.Select(m => new EventMarkViewModel
    {
        Rank = Rank(ctx.Marks, m),
        Who = m.Who,
        Name = m.Name,
        Slug = ctx.IsRelay ? null : m.AthleteSlug,
        Class = m.Class,
        Season = m.Dto.SeasonName,
        When = ShortDateLabel(m.Dto.MeetDate, m.Dto.MeetName),
        MeetName = IsUnknownMeet(m.Dto.MeetName) ? null : MeetLabel(m.Dto.MeetName),
        MeetSlug = m.MeetSlug,
        Mark = m.Mark
    }).ToList();

    /// <summary>Equal marks share a place. The list is best first, so the place is where that mark first appears.</summary>
    private static int Rank(List<Entry> sorted, Entry mark) => sorted.FindIndex(m => m.Value.Equals(mark.Value)) + 1;

    private static string Slug(string text) => new SlugHelper().GenerateSlug(text);

    private static string FormatMark(double? seconds, double? inches, string eventName = "") => seconds.HasValue ? YardRaces.Time(eventName, seconds.Value) : Distance(inches ?? 0);

    [GeneratedRegex(@"^\d-Person (.+) Relay$", RegexOptions.IgnoreCase)]
    private static partial Regex MultiPerson();

    [GeneratedRegex(@"\b4x(\d+(?:M| Yard))\b", RegexOptions.IgnoreCase)]
    private static partial Regex Legs();

    private sealed record Context(EventPageData Data, LeaderboardPerformanceDto First, bool IsField, bool IsRelay, List<Entry> Marks)
    {
        private bool IsVertical { get; } = First.EventName.Contains("High Jump", StringComparison.OrdinalIgnoreCase) || First.EventName.Contains("Vault", StringComparison.OrdinalIgnoreCase);
        public bool IsYard { get; } = YardRaces.IsYardRace(First.EventName);
        public string Better => !IsField ? "faster" : IsVertical ? "higher" : "farther";
        public string Best => !IsField ? "fastest" : IsVertical ? "highest" : "farthest";

        /// <summary>One line in a "best per" list: a person, or the people in a relay.</summary>
        public string Unit { get; } = !IsRelay ? "person" : Marks.Max(m => m.Members.Count) switch { 2 => "pair", 3 => "trio", 4 => "foursome", _ => "team" };

        public bool IsBetter(double a, double b) => IsField ? a > b : a < b;

        /// <summary>"6.28 seconds" in a race, "0-10.50" in a field event.</summary>
        public string Gap(Entry a, Entry b)
        {
            var gap = Math.Abs(a.Value - b.Value);
            return !IsField ? TimeGap(gap) : Distance(gap);
        }

        /// <summary>Some graduates are still flagged active, so the graduation year has to agree.</summary>
        public bool OnTeam(bool isActive, int? graduationYear) => isActive && graduationYear >= Data.CurrentSeasonYear;
    }

    private sealed class Entry
    {
        public Entry(LeaderboardPerformanceDto dto, bool isField, List<RelayMemberDto> members, Dictionary<string, int> who)
        {
            Dto = dto;
            Members = members;
            Value = (isField ? dto.DistanceInches : dto.TimeSeconds)!.Value;
            Mark = isField ? Distance(Value) : YardRaces.Time(dto.EventName, Value);
            YardNote = YardRaces.About(dto.EventName, dto.TimeSeconds) is { } about ? UpperFirst(about) : null;
            var relay = dto.AthleteId is null;
            FullNames = relay
                ? members.Count > 0 ? members.Select(m => $"{m.FirstName} {m.LastName}").ToList() : ["Names not on file"]
                : [$"{dto.AthleteFirstName} {dto.AthleteLastName}"];
            ShortNames = members.Count > 0 ? LastNames(FullNames) : FullNames;
            Name = string.Join(", ", ShortNames);
            Class = relay ? null : ClassYearCalculator.GetClassAtTimeOfPerformance(dto.GraduationYear, dto.MeetDate);
            var key = !relay ? $"a{dto.AthleteId}"
                : members.Count == 0 ? $"p{dto.PerformanceId}"
                : string.Join('-', members.Select(m => m.AthleteId).Order());
            Who = who.TryGetValue(key, out var known) ? known : who[key] = who.Count + 1;
        }

        public LeaderboardPerformanceDto Dto { get; }
        public List<RelayMemberDto> Members { get; }
        public double Value { get; }
        public string Mark { get; }
        public string? YardNote { get; }
        public List<string> FullNames { get; }
        /// <summary>Last names for a relay, the full name for one person.</summary>
        public List<string> ShortNames { get; }
        public string Name { get; }
        public string? Class { get; }
        public int Who { get; }
        public int Year => Dto.MeetDate.Year;
        public string MeetSlug => Slug(Dto.MeetName);
        public string MeetHref => $"/meets/{MeetSlug}";
        public string AthleteSlug => Slug($"{Dto.AthleteFirstName}-{Dto.AthleteLastName}");
        public string AthleteHref => $"/roster/{AthleteSlug}";
    }
}
