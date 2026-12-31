using System.Text.RegularExpressions;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels;

namespace CloverleafTrack.Services;

/// <summary>
/// Turns the grouped athlete lists into what the roster pages show: event names only (no marks), each event once even when it was
/// done both indoors and outdoors, individual events before relays, people by last name.
/// </summary>
public static partial class RosterBuilder
{
    /// <summary>Display order. Not the enum order.</summary>
    private static readonly EventCategory[] GroupOrder =
        [EventCategory.Sprints, EventCategory.Distance, EventCategory.Hurdles, EventCategory.Jumps, EventCategory.Throws];

    public static RosterViewModel Build(
        IReadOnlyDictionary<EventCategory, List<AthleteViewModel>> active,
        IReadOnlyDictionary<int, List<AthleteViewModel>> former)
    {
        var groups = GroupOrder
            .Where(active.ContainsKey)
            .Select(category => new RosterGroupViewModel
            {
                Category = category,
                Athletes = ByLastName(active[category])
                    .Select(a => new RosterEntryViewModel
                    {
                        FullName = a.FullName,
                        Slug = a.AthleteSlug,
                        Gender = a.Gender,
                        ClassShort = ShortClass(a.Class),
                        Events = EventNames(a.EventsInCategory)
                    })
                    .ToList()
            })
            .ToList();

        return new RosterViewModel
        {
            Groups = groups,
            HasFreshmen = groups.SelectMany(g => g.Athletes).Any(a => a.ClassShort == "Fr"),
            AthleteCount = active.Values.SelectMany(x => x).Select(a => a.Id).Distinct().Count(),
            FormerAthleteCount = former.Values.Sum(x => x.Count),
            EarliestFormerClass = former.Count == 0 ? null : former.Keys.Min()
        };
    }

    public static FormerRosterViewModel BuildFormer(IReadOnlyDictionary<int, List<AthleteViewModel>> former, int currentSeason) => new()
    {
        DefaultClass = former.Count == 0 ? null : former.Keys.Where(y => y < currentSeason).DefaultIfEmpty(former.Keys.Max()).Max(),
        Classes = former
            .OrderByDescending(x => x.Key)
            .Select(x => new FormerClassViewModel
            {
                Year = x.Key,
                Athletes = ByLastName(x.Value)
                    .Select(a => new FormerAthleteViewModel
                    {
                        FullName = a.FullName,
                        Slug = a.AthleteSlug,
                        MainEvent = a.TopEvent is null ? null : ShortEventName(a.TopEvent.Name)
                    })
                    .ToList()
            })
            .ToList()
    };

    internal static List<string> EventNames(IEnumerable<EventParticipationViewModel> events)
    {
        var names = events
            .OrderBy(e => e.IsRelay)
            .ThenBy(e => e.IsRelay ? RelayKind(e.Name) : 0)
            .ThenBy(e => e.Name.StartsWith("Seated", StringComparison.OrdinalIgnoreCase))
            .ThenBy(e => IsMultiPersonField(e.Name) ? 0 : Distance(e.Name) ?? e.SortOrder)
            .ThenBy(e => IsMultiPersonField(e.Name) ? e.Name[(e.Name.IndexOf(' ') + 1)..] : string.Empty)
            .ThenBy(e => e.Name)
            .Select(e => ShortEventName(e.Name))
            .Distinct()
            .ToList();

        // One sentence-style list: "Shot put, discus, 3-person discus".
        return names.Select((name, i) => i == 0 ? name : LowerFirstWord(name)).ToList();
    }

    /// <summary>"4x400M Relay" to "4x400M", "800M Sprint Medley" to "800M sprint medley", "3-Person Discus Relay" to "3-person discus".</summary>
    internal static string ShortEventName(string name)
    {
        var trimmed = RedundantRelayWord().Replace(name.Trim(), "$1");
        var lowered = CapitalisedWord().Replace(trimmed, m => m.Value.ToLowerInvariant());
        return lowered.Length == 0 ? lowered : char.ToUpperInvariant(lowered[0]) + lowered[1..];
    }

    private static string LowerFirstWord(string name) =>
        name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) && !name.StartsWith("Swedish", StringComparison.Ordinal) ? char.ToLowerInvariant(name[0]) + name[1..] : name;

    private static int RelayKind(string name) =>
        IsMultiPersonField(name) ? 2 : LegsByDistance().IsMatch(name) ? 0 : 1;

    private static bool IsMultiPersonField(string name) => MultiPerson().IsMatch(name);

    /// <summary>Total metres, so 4x100M sorts before 4x200M and 800M before 1600M. Null when the name has no distance.</summary>
    private static int? Distance(string name)
    {
        var legs = LegsByDistance().Match(name);
        if (legs.Success) return int.Parse(legs.Groups[1].Value) * int.Parse(legs.Groups[2].Value);

        var single = SingleDistance().Match(name);
        if (!single.Success) return null;
        return int.Parse(single.Groups[1].Value) * (single.Groups[2].Value.Equals("K", StringComparison.OrdinalIgnoreCase) ? 1000 : 1);
    }

    private static IEnumerable<AthleteViewModel> ByLastName(IEnumerable<AthleteViewModel> athletes) =>
        athletes.OrderBy(a => a.LastName, StringComparer.OrdinalIgnoreCase).ThenBy(a => a.FirstName, StringComparer.OrdinalIgnoreCase);

    private static string ShortClass(string className) => className switch
    {
        "Freshman" => "Fr",
        "Sophomore" => "So",
        "Junior" => "Jr",
        "Senior" => "Sr",
        _ => string.Empty
    };

    // Only where the rest of the name already says it is a relay; "Swedish Relay" keeps the word.
    [GeneratedRegex(@"^((?:Mixed )?\d+x\d+(?:M| Yard)(?: Steeple)?|\d-Person .+) Relay$", RegexOptions.IgnoreCase)]
    private static partial Regex RedundantRelayWord();

    [GeneratedRegex("(?!Swedish)[A-Z](?=[a-z])")]
    private static partial Regex CapitalisedWord();

    [GeneratedRegex(@"(\d+)x(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex LegsByDistance();

    [GeneratedRegex(@"(\d+)\s?(K|M|Yards?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SingleDistance();

    [GeneratedRegex(@"^\d-Person ", RegexOptions.IgnoreCase)]
    private static partial Regex MultiPerson();
}
