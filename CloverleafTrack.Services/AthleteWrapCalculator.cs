using CloverleafTrack.ViewModels.Athletes;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

/// <summary>
/// Builds the athlete career wrap from the athlete detail view model, so the wrap and the athlete page can never disagree.
/// Pure: no I/O. PR counts use the at-the-time flag and are the same number as on the athlete page.
/// </summary>
public static class AthleteWrapCalculator
{
    public const int MaxImprovements = 5;
    public const int MaxBests = 10;

    /// <summary>Seasons ending in or before this year only have scoring performances recorded (same cut-off as MeetScore).</summary>
    private const int LastPartialSeasonEndYear = 2020;

    public static AthleteWrapViewModel Build(AthleteDetailsViewModel d, string slug)
    {
        var vm = new AthleteWrapViewModel
        {
            AthleteId = d.AthleteId,
            Slug = slug,
            FullName = d.FullName,
            GraduationYear = d.GraduationYear,
            Gender = d.Gender,
            Class = d.Class,
            SummaryText = d.SummaryText,
            SummaryHtml = d.SummaryHtml
        };

        var chronological = d.Seasons.OrderBy(s => SeasonSortKey(s.SeasonName)).ToList();
        vm.Seasons = chronological.Count;
        vm.FirstSeason = chronological.FirstOrDefault()?.SeasonName ?? string.Empty;
        vm.LastSeason = chronological.LastOrDefault()?.SeasonName ?? string.Empty;
        vm.HasPartialSeasons = chronological.Any(s => SeasonEndYear(s.SeasonName) is { } y && y <= LastPartialSeasonEndYear);

        var all = chronological.SelectMany(s => s.EventGroups.SelectMany(g => g.Performances.Select(p => (Season: s, Group: g, Perf: p)))).ToList();
        vm.Meets = all.Select(x => (x.Perf.MeetName, x.Perf.Date.Date)).Distinct().Count();
        vm.Results = all.Count(x => x.Perf.HasMark);
        vm.PRs = d.TotalPRs;
        vm.SchoolRecords = d.TotalSchoolRecords;
        vm.TopTenEvents = d.PersonalRecords.Count(r => r.AllTimeRank is <= 10);

        vm.SeasonRows = chronological.Select(s => new AthleteWrapSeason
        {
            Name = s.SeasonName,
            Class = ClassForSeason(d.GraduationYear, s.SeasonName),
            Events = s.EventGroups.Count,
            Meets = s.EventGroups.SelectMany(g => g.Performances).Select(p => (p.MeetName, p.Date.Date)).Distinct().Count(),
            IsPartial = IsPartial(s.SeasonName),
            Results = s.EventGroups.Sum(g => g.Performances.Count(p => p.HasMark)),
            PRs = IsPartial(s.SeasonName) ? 0 : s.EventGroups.Sum(g => g.Performances.Count(p => p.IsPersonalBest && !p.IsRelay)),
            SchoolRecords = s.EventGroups.Count(g => g.Performances.Any(p => p.IsSchoolRecord || p.BrokeRecord)),
            SchoolRecordsSinceBroken = s.EventGroups.Count(g => g.Performances.Any(p => p.BrokeRecord) && !g.Performances.Any(p => p.IsSchoolRecord))
        }).ToList();

        vm.Bests = d.PersonalRecords
            .OrderByDescending(r => r.Percentile ?? 0)
            .ThenBy(r => r.EventCategorySortOrder).ThenBy(r => r.EventSortOrder)
            .Take(MaxBests)
            .Select(r => new AthleteWrapBest
            {
                EventLabel = Label(r.EventName, r.Environment),
                Mark = r.Performance,
                MeetName = r.MeetName,
                Date = r.Date,
                Percentile = r.Percentile,
                AllTimeRank = r.AllTimeRank,
                IsSchoolRecord = r.IsSchoolRecord,
                IsRelay = r.IsRelay
            }).ToList();

        vm.Improvements = Improvements(d, all.Select(x => x.Group).Distinct().ToList(), all);
        return vm;
    }

    private static List<AthleteWrapImprovement> Improvements(
        AthleteDetailsViewModel d,
        List<EventPerformanceGroupViewModel> groups,
        List<(SeasonPerformanceViewModel Season, EventPerformanceGroupViewModel Group, IndividualPerformanceViewModel Perf)> all)
    {
        var result = new List<AthleteWrapImprovement>();

        foreach (var byEvent in groups.GroupBy(g => (g.EventId, g.Environment)))
        {
            var marks = all
                .Where(x => x.Group.EventId == byEvent.Key.EventId && x.Group.Environment == byEvent.Key.Environment)
                .Where(x => !x.Perf.IsRelay && x.Perf.HasMark && x.Perf.RawValue.HasValue)
                .OrderBy(x => x.Perf.Date)
                .ToList();

            var isField = byEvent.First().IsFieldEvent;
            var count = marks.Count;
            // One mark per meet, the best: a final faster than its prelim is not an improvement over a career.
            marks = marks.GroupBy(x => (x.Perf.Date.Date, x.Perf.MeetName))
                .Select(m => isField ? m.MaxBy(x => x.Perf.RawValue) : m.MinBy(x => x.Perf.RawValue)).ToList();
            if (marks.Count < 2) continue;

            var first = marks.First();
            var best = isField ? marks.OrderByDescending(x => x.Perf.RawValue).First() : marks.OrderBy(x => x.Perf.RawValue).First();
            // An unknown meet's date is made up within its year, so nobody knows which of the two came first.
            if (first.Perf.Date.Year == best.Perf.Date.Year && (PageText.IsUnknownMeet(first.Perf.MeetName) || PageText.IsUnknownMeet(best.Perf.MeetName))) continue;
            var gain = isField ? best.Perf.RawValue!.Value - first.Perf.RawValue!.Value : first.Perf.RawValue!.Value - best.Perf.RawValue!.Value;
            if (gain <= 0 || first.Perf.RawValue.Value <= 0) continue;

            result.Add(new AthleteWrapImprovement
            {
                EventLabel = Label(byEvent.First().EventName, byEvent.Key.Environment),
                First = first.Perf.Performance,
                Best = best.Perf.Performance,
                Change = FormatChange(gain, isField),
                Percent = gain / first.Perf.RawValue.Value * 100,
                Performances = count,
                EventName = byEvent.First().EventName,
                EventKey = byEvent.First().EventKey,
                Environment = byEvent.Key.Environment,
                IsField = isField,
                Gain = gain,
                Seasons = all.Select(x => x.Season).Distinct()
                    .Count(s => SeasonSortKey(s.SeasonName) >= SeasonSortKey(first.Season.SeasonName) && SeasonSortKey(s.SeasonName) <= SeasonSortKey(best.Season.SeasonName))
            });
        }

        return result.OrderByDescending(i => i.Percent).Take(MaxImprovements).ToList();
    }

    /// <summary>
    /// Change in the mark itself, signed by direction: a faster time is "-3.40s" (the time went down), a longer throw or jump is
    /// "+2' 1"". The career chart's own "improvement" string is unsigned in meaning ("+3.40s" = 3.40s faster) and reads as a slower
    /// time on a wrap, so it is not reused. BRAIN.md [C128].
    /// </summary>
    public static string FormatChange(double gain, bool isField)
    {
        if (isField)
        {
            var feet = (int)(gain / 12);
            var inches = gain % 12;
            return feet > 0 ? $"+{feet}' {inches:0.##}\"" : $"+{inches:0.##}\"";
        }

        var ts = TimeSpan.FromSeconds(gain);
        return ts.TotalMinutes >= 1 ? $"-{ts:m\\:ss\\.ff}" : $"-{gain:0.00}s";
    }

    /// <summary>Outdoor is the default; indoor events are marked so "800M" never means two things.</summary>
    public static string Label(string eventName, Environment environment) => environment == Environment.Indoor ? $"{eventName} (indoor)" : eventName;

    internal static bool IsPartial(string seasonName) => SeasonEndYear(seasonName) is <= LastPartialSeasonEndYear;

    private static int? SeasonEndYear(string seasonName)
    {
        var parts = seasonName.Split('-');
        return parts.Length == 2 && int.TryParse(parts[1], out var y) ? y : null;
    }

    private static int SeasonSortKey(string seasonName) => SeasonEndYear(seasonName) ?? 0;

    private static string? ClassForSeason(int graduationYear, string seasonName) =>
        SeasonEndYear(seasonName) is { } y ? ClassYearCalculator.GetClassAtTimeOfPerformance(graduationYear, new DateTime(y, 3, 1)) : null;
}
