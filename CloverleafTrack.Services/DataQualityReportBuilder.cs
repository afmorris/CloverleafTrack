using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Admin.DataQuality;
using static CloverleafTrack.Services.PageText;

namespace CloverleafTrack.Services;

/// <summary>
/// Lists data that is probably wrong, for a person to check. Pure, and it never fixes anything: several real results look wrong (December 2026 audit, part C).
/// </summary>
public static class DataQualityReportBuilder
{
    /// <summary>A relay is listed when it is this far outside the middle half of the event's marks.</summary>
    public const double RelayTolerance = 0.25;

    /// <summary>Below this many marks an event has no typical range.</summary>
    public const int MinRelayMarks = 8;

    public static DataQualityViewModel Build(DataQualityDto data, IReadOnlyList<DataQualityFindingViewModel> staleSummaries)
    {
        var marks = data.Marks.ToDictionary(m => m.PerformanceId);
        var people = data.People.ToLookup(p => p.PerformanceId);
        return new DataQualityViewModel
        {
            Checks =
            [
                Check("Results after the class year", "Athletes with a result after June 30 of their class year. Either the class year is wrong, or the result belongs to someone else.", AfterClassYear(data, marks)),
                Check("Relay marks far from the usual", $"Relays more than {RelayTolerance:P0} outside the middle half of that event's marks. The fun 4x400M relays of about eight minutes are real and left out.", OddRelays(data, people)),
                Check("Girls and boys mixed up", "A boy in a girls event or a girl in a boys event. Mixed relays are left out.", WrongGender(data, marks)),
                Check("Same result twice", "The same athlete, or the same relay team, more than once in one event at one meet.", Duplicates(data, people)),
                Check("Places that contradict the marks", "A better mark with a worse place, at the same meet and in the same event. A time from the final is used when it is on file.", WrongPlaces(data, marks, people)),
                Check("Season recaps that need regeneration", "Approved season recaps that no longer match the results. Meet and athlete recaps are not on the public site, so they are left out.", staleSummaries)
            ]
        };
    }

    private static DataQualityCheckViewModel Check(string title, string explanation, IEnumerable<DataQualityFindingViewModel> findings) =>
        new() { Title = title, Explanation = explanation, Findings = findings.ToList() };

    private static IEnumerable<DataQualityFindingViewModel> AfterClassYear(DataQualityDto data, Dictionary<int, QualityMarkDto> marks) =>
        data.People.Where(p => marks[p.PerformanceId].MeetDate.Date > new DateTime(p.GraduationYear, 6, 30))
            .GroupBy(p => p.AthleteId)
            .OrderByDescending(g => g.First().GraduationYear).ThenBy(g => g.First().Name)
            .Select(g =>
            {
                var last = g.Select(p => marks[p.PerformanceId]).MaxBy(m => m.MeetDate)!;
                return new DataQualityFindingViewModel($"{g.First().Name}, class of {g.First().GraduationYear}",
                    $"{Count(g.Count(), "result")} after graduating, the last at {Where(last)}", $"/Admin/Athletes/Edit/{g.Key}");
            });

    private static IEnumerable<DataQualityFindingViewModel> OddRelays(DataQualityDto data, ILookup<int, QualityPersonDto> people)
    {
        foreach (var ev in data.Marks.Where(m => m.IsRelay && Value(m) != null).GroupBy(m => m.EventId))
        {
            var values = ev.Select(m => Value(m)!.Value).Order().ToList();
            if (values.Count < MinRelayMarks) continue;
            var low = values[values.Count / 4] * (1 - RelayTolerance);
            var high = values[values.Count * 3 / 4] * (1 + RelayTolerance);
            foreach (var m in ev.Where(m => (Value(m) < low || Value(m) > high) && !IsFunRelay(m)).OrderBy(m => m.MeetDate))
                yield return Finding(m, people, $"The usual is {Text(m, values[values.Count / 2])}");
        }
    }

    /// <summary>Tony, October 17, 2026: 4x400M times near 8:00 are real, from the fun "4x4" relays at duals. Never report them.</summary>
    private static bool IsFunRelay(QualityMarkDto m) => m.EventName.StartsWith("4x400M", StringComparison.OrdinalIgnoreCase) && m.TimeSeconds is >= 420 and <= 510;

    private static IEnumerable<DataQualityFindingViewModel> WrongGender(DataQualityDto data, Dictionary<int, QualityMarkDto> marks) =>
        data.People.Where(p => marks[p.PerformanceId].EventGender is Gender.Male or Gender.Female && p.Gender != marks[p.PerformanceId].EventGender)
            .GroupBy(p => p.PerformanceId).OrderBy(g => marks[g.Key].MeetDate)
            .Select(g => new DataQualityFindingViewModel(Label(marks[g.Key]), $"{string.Join(", ", g.Select(p => p.Name))} at {Where(marks[g.Key])}", EditHref(marks[g.Key])));

    private static IEnumerable<DataQualityFindingViewModel> Duplicates(DataQualityDto data, ILookup<int, QualityPersonDto> people) =>
        data.Marks.Where(m => people[m.PerformanceId].Any())
            .GroupBy(m => (m.MeetId, m.EventId, m.IsRelay, Team: string.Join(",", people[m.PerformanceId].Select(p => p.AthleteId).Order())))
            .Where(g => g.Count() > 1).OrderBy(g => g.First().MeetDate)
            .Select(g => Finding(g.Last(), people, "On file as " + string.Join(" and ", g.Select(MarkText))));

    private static IEnumerable<DataQualityFindingViewModel> WrongPlaces(DataQualityDto data, Dictionary<int, QualityMarkDto> marks, ILookup<int, QualityPersonDto> people)
    {
        var groups = data.Places.Where(p => Value(marks[p.PerformanceId]) != null)
            .Select(p => (p.Place, p.School, Mark: marks[p.PerformanceId]))
            .GroupBy(p => (p.Mark.MeetId, p.Mark.EventId, p.School)).OrderBy(g => g.First().Mark.MeetDate);
        foreach (var group in groups)
        {
            foreach (var better in group.OrderBy(p => p.Place))
            {
                // The worst case only, so one wrong place is one line. A finalist and someone who missed the final can't be compared.
                var worse = group.Where(o => o.Place < better.Place && o.Mark.FinalSeconds.HasValue == better.Mark.FinalSeconds.HasValue && Beats(better.Mark, o.Mark))
                    .OrderBy(o => o.Place).Select(o => ((int Place, QualityMarkDto Mark)?)(o.Place, o.Mark)).FirstOrDefault();
                if (worse == null) continue;
                var against = group.Key.School == null ? "" : $" against {group.Key.School}";
                yield return Finding(better.Mark, people, $"{Ordinal(better.Place)}{against}, behind {Names(worse.Value.Mark, people)} in {Ordinal(worse.Value.Place)} with {PlacedText(worse.Value.Mark)}");
            }
        }
    }

    private static bool Beats(QualityMarkDto a, QualityMarkDto b) => a.DistanceInches.HasValue
        ? a.DistanceInches - b.DistanceInches > 0.001
        : (b.FinalSeconds ?? b.TimeSeconds) - (a.FinalSeconds ?? a.TimeSeconds) > 0.001;

    private static DataQualityFindingViewModel Finding(QualityMarkDto m, ILookup<int, QualityPersonDto> people, string detail) =>
        new($"{Names(m, people)}, {Label(m)}, {PlacedText(m)}", $"{detail}. {UpperFirst(Where(m))}", EditHref(m));

    private static string Names(QualityMarkDto m, ILookup<int, QualityPersonDto> people) =>
        people[m.PerformanceId].Any() ? string.Join(" / ", people[m.PerformanceId].Select(p => p.Name)) : "No names on file";

    private static double? Value(QualityMarkDto m) => m.TimeSeconds ?? m.DistanceInches;
    private static string Text(QualityMarkDto m, double value) => m.TimeSeconds.HasValue ? Time(value) : Distance(value);
    private static string MarkText(QualityMarkDto m) => Value(m) is { } value ? Text(m, value) : "no mark";
    private static string PlacedText(QualityMarkDto m) => m.FinalSeconds is { } final ? Time(final) : MarkText(m);
    private static string Label(QualityMarkDto m) => LowerFirst(TeamEventLabel(m.EventGender, m.EventName, m.Environment));
    private static string Where(QualityMarkDto m) => $"{m.MeetName}, {DateLabel(m.MeetDate, m.MeetName)}";
    private static string EditHref(QualityMarkDto m) => $"/Admin/Performances/Edit/{m.PerformanceId}";
}
