using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Leaderboard;
using static CloverleafTrack.Services.PageText;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>Turns the best mark in each event into the Records page: four views (team and season), each split into event groups.</summary>
public static class RecordsPageBuilder
{
    /// <summary>In phone order. On a wide screen the left and right columns each keep this order.</summary>
    private static readonly (string Key, string Name, bool Left)[] GroupOrder =
    [
        ("sprints", "Sprints", true),
        ("relays", "Relays", false),
        ("distance", "Distance", true),
        ("hurdles", "Hurdles", false),
        ("jumps", "Jumps", false),
        ("throws", "Throws", true),
        ("field-relays", "Field event relays", true),
        ("yards", "Races in yards", true)
    ];

    public static RecordsPageViewModel Build(IReadOnlyList<LeaderboardDto> best, IReadOnlyList<Season> seasons, DateTime today)
    {
        var records = best.Where(r => r.TimeSeconds.HasValue || r.DistanceInches.HasValue).ToList();
        var (newSeasonId, lede) = NewRecords(records, seasons, today);

        var views = new List<RecordsViewViewModel>();
        foreach (var environment in new[] { Environment.Outdoor, Environment.Indoor })
        foreach (var gender in new[] { Gender.Male, Gender.Female })
        {
            // A mixed relay is a boys record and a girls record, so it is in both lists.
            var rows = records.Where(r => r.Environment == environment && (r.Gender == gender || r.Gender == Gender.Mixed)).ToList();
            if (rows.All(r => r.Gender == Gender.Mixed)) continue;

            var team = gender == Gender.Male ? "Boys" : "Girls";
            views.Add(new RecordsViewViewModel
            {
                Team = team.ToLowerInvariant(),
                Season = environment.ToString().ToLowerInvariant(),
                Title = $"{team} {environment.ToString().ToLowerInvariant()}",
                Groups = Groups(rows, newSeasonId)
            });
        }

        return new RecordsPageViewModel
        {
            Lede = lede,
            Views = views,
            Groups = views.SelectMany(v => v.Groups).DistinctBy(g => g.Key).OrderBy(g => g.PhoneOrder).ToList()
        };
    }

    private static List<RecordsGroupViewModel> Groups(List<LeaderboardDto> records, int? newSeasonId)
    {
        var byGroup = records.ToLookup(GroupKey);
        return GroupOrder
            .Select((g, i) => new RecordsGroupViewModel
            {
                Key = g.Key,
                PhoneOrder = i,
                IsLeftColumn = g.Left,
                List = new EventListViewModel
                {
                    Title = g.Name,
                    Note = g.Key == "yards" ? "Run until about 1980. The best time on file in each, not a school record." : null,
                    Rows = byGroup[g.Key].OrderBy(r => g.Key == "yards" && r.EventCategory == EventCategory.Relays).ThenBy(r => r.EventSortOrder).Select(r => Row(r, newSeasonId)).ToList()
                }
            })
            .Where(g => g.List.Rows.Count > 0)
            .ToList();
    }

    private static EventRowViewModel Row(LeaderboardDto record, int? newSeasonId)
    {
        var isNew = newSeasonId.HasValue && record.SeasonId == newSeasonId;
        return new EventRowViewModel
        {
            Href = EventHref(record.EventKey),
            Name = EventName(record),
            Detail = Holder(record),
            Mark = record.TimeSeconds.HasValue ? YardRaces.Time(record.EventName, record.TimeSeconds.Value) : Distance(record.DistanceInches!.Value),
            Note = isNew ? $"New in {record.MeetDate.Year}" : $"{record.MeetDate.Year}",
            NoteIsAchievement = isNew
        };
    }

    /// <summary>The heading already says "Field event relays", so those drop the word; running relays keep it, except medleys.</summary>
    private static string EventName(LeaderboardDto record)
    {
        if (IsFieldRelay(record)) return RosterBuilder.ShortEventName(record.EventName);
        var label = EventLabel(record.EventName, Environment.Outdoor);
        return label.EndsWith("medley relay", StringComparison.Ordinal) ? label[..^" relay".Length] : label;
    }

    private static string Holder(LeaderboardDto record)
    {
        if (!string.IsNullOrWhiteSpace(record.AthleteLastName)) return $"{record.AthleteFirstName} {record.AthleteLastName}".Trim();
        var names = (record.RelayName ?? "").Split("|~|", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return names.Length == 0 ? "Names not on file" : string.Join(", ", LastNames(names));
    }

    private static string GroupKey(LeaderboardDto record) => YardRaces.IsYardRace(record.EventName) ? "yards" : IsFieldRelay(record) ? "field-relays" : record.EventCategory switch
    {
        EventCategory.Sprints => "sprints",
        EventCategory.Distance => "distance",
        EventCategory.Hurdles => "hurdles",
        EventCategory.Jumps => "jumps",
        EventCategory.Throws => "throws",
        _ => "relays"
    };

    private static bool IsFieldRelay(LeaderboardDto record) =>
        record.EventType is EventType.FieldRelay or EventType.JumpRelay or EventType.ThrowsRelay;

    /// <summary>"New" means this season, or last season until this one has a record of its own.</summary>
    private static (int? SeasonId, string Lede) NewRecords(List<LeaderboardDto> records, IReadOnlyList<Season> seasons, DateTime today)
    {
        const string intro = "The best mark in every event and relay, and the year it was set.";
        var current = seasons.FirstOrDefault(s => s.IsCurrentSeason);
        if (current is null) return (null, intro);
        var last = seasons.Where(s => s.StartDate < current.StartDate).MaxBy(s => s.StartDate);

        var over = current.EndDate.Date < today.Date;
        foreach (var (season, label) in over ? [(current, "last season")] : new[] { (current, "this season"), (last, "last season") })
        {
            var count = season is null ? 0 : records.Count(r => r.SeasonId == season.Id);
            if (count > 0) return (season!.Id, $"{intro} {(count == 1 ? "One of them is" : $"{UpperFirst(NumberWord(count))} of them are")} from {label}.");
        }

        return (null, intro);
    }
}
