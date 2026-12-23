using System.Globalization;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Seasons;
using static CloverleafTrack.Services.PageText;

namespace CloverleafTrack.Services;

/// <summary>Every season on one page: the last three as cards, then a list. Counts match the Meets page.</summary>
public static class SeasonsPageBuilder
{
    private const int Cards = 3, Listed = 8;

    public static SeasonsPageViewModel Build(MeetsIndexViewModel index, DateTime? firstPractice, DateTime today)
    {
        today = today.Date;
        var seasons = index.Seasons.Where(s => s.Meets.Count > 0).ToList();
        var rows = seasons.Select(s => Row(s, today)).ToList();

        var latest = rows.Take(Cards).ToList();
        var most = seasons.Take(Cards).Max(s => (int?)Number(s)) ?? 0;
        foreach (var (row, season) in latest.Zip(seasons)) row.Share = most == 0 ? 0 : (int)Math.Round(100.0 * Number(season) / most);

        return new SeasonsPageViewModel
        {
            Lede = Lede(seasons, firstPractice, today),
            Latest = latest,
            Earlier = rows.Skip(Cards).Take(Listed).ToList(),
            Rest = rows.Skip(Cards + Listed).ToList()
        };
    }

    private static string Lede(List<SeasonMeetsViewModel> seasons, DateTime? firstPractice, DateTime today)
    {
        if (seasons.Count == 0) return "No results on file yet.";
        var first = seasons.SelectMany(s => s.Meets).Min(m => m.Date.Year);
        var practice = firstPractice is { } p && p.Date >= today ? $" Practice for this season starts {p.ToString("MMMM d", CultureInfo.InvariantCulture)}." : "";
        return $"Results going back to {first}.{practice}";
    }

    private static bool CountPrs(SeasonMeetsViewModel season) => MeetScoreCalculator.IsCompleteEra(season.StartDate);

    private static int Number(SeasonMeetsViewModel season) => CountPrs(season) ? season.TotalPRs : season.Meets.Sum(m => m.PerformanceCount);

    private static SeasonRowViewModel Row(SeasonMeetsViewModel season, DateTime today)
    {
        var done = MeetsPageBuilder.CountMeets(season.Meets.Where(m => !MeetsPageBuilder.IsUpcoming(m, today)));
        var started = season.Meets.Any(m => m.PerformanceCount > 0);
        return new SeasonRowViewModel
        {
            // A season without results has an empty wrap, but its schedule is on the Meets page.
            Href = started ? $"/seasons/{season.SeasonName}/wrap" : $"/meets#{season.SeasonName}",
            Label = SeasonLabel(season.SeasonName),
            Meets = started ? Count(done, "meet") : $"{Count(MeetsPageBuilder.CountMeets(season.Meets), "meet")} scheduled",
            SchoolRecords = season.SchoolRecordEvents > 0 ? Count(season.SchoolRecordEvents, "school record") : null,
            Number = started ? Number(season).ToString("N0", CultureInfo.InvariantCulture) : null,
            NumberLabel = started ? (CountPrs(season) ? "personal record" : "mark") + (Number(season) == 1 ? "" : "s") : null
        };
    }
}
