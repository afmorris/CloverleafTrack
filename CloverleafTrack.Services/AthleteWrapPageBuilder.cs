using System.Globalization;
using CloverleafTrack.ViewModels.Athletes;
using CloverleafTrack.ViewModels.Home;
using static CloverleafTrack.Services.PageText;

namespace CloverleafTrack.Services;

/// <summary>
/// Words the career wrap page. The numbers come from <see cref="AthleteWrapCalculator"/>, and the bests from the athlete page, so
/// the two pages can't disagree.
/// </summary>
public static class AthleteWrapPageBuilder
{
    private const int BestsPerList = 5;

    public static AthleteWrapPageViewModel Build(AthleteDetailsViewModel details, string slug)
    {
        var wrap = AthleteWrapCalculator.Build(details, slug);
        var onTeam = !details.Class.EndsWith("Graduate", StringComparison.Ordinal);
        var page = new AthleteWrapPageViewModel { Wrap = wrap };
        if (!wrap.HasData)
        {
            page.Lede = onTeam ? "No results yet." : "No results on file.";
            return page;
        }

        var countPrs = wrap.CountsPersonalRecords;
        page.Lede = Lede(wrap, countPrs, onTeam);
        page.When = $"Class of {wrap.GraduationYear}, {(wrap.Seasons == 1 ? SeasonLabel(wrap.FirstSeason) : $"{SeasonLabel(wrap.FirstSeason)} to {SeasonLabel(wrap.LastSeason)}")}.";
        page.Note = !wrap.HasPartialSeasons ? null
            : countPrs ? "Only some results from before 2020–21 are on file, so personal records are counted from then on." : $"Only some results from {(wrap.Seasons == 1 ? "this season" : "these seasons")} are on file, mostly the ones that scored.";
        page.Counts = new[]
        {
            Number(wrap.Seasons, "season"),
            Number(wrap.Meets, "meet"),
            countPrs ? Number(wrap.PRs, "personal record") : Number(wrap.Results, "mark"),
            wrap.SchoolRecords == 0 ? null : new HomeCountViewModel(Text(wrap.SchoolRecords), wrap.SchoolRecords == 1 ? "school record held" : "school records held", true)
        }.OfType<HomeCountViewModel>().ToList();

        page.Bests = AthletePageBuilder.Build(details).Bests.Select(b => new AthleteWrapListViewModel(b.Title, b.Subtitle, Top(b.Rows).Select(Best).ToList())).ToList();
        page.Improvements = wrap.Improvements.Select(i => new HomeRowViewModel
        {
            Href = EventHref(i.EventKey),
            Name = EventLabel(i.EventName, i.Environment, suffix: true),
            Detail = $"{Primes(i.First)} to {Primes(i.Best)}",
            Achievement = i.IsField ? $"+{Length(i.Gain)}" : $"{TimeGap(i.Gain)} faster"
        }).ToList();
        page.Seasons = wrap.SeasonRows.Select(s => new HomeRowViewModel
        {
            Href = $"/seasons/{s.Name}/wrap",
            Name = SeasonLabel(s.Name),
            Detail = string.Join(", ", new[] { s.Class, Count(s.Meets, "meet"), Count(s.Events, "event") }.Where(p => !string.IsNullOrEmpty(p))),
            Mark = s.IsPartial || s.PRs == 0 ? "" : Count(s.PRs, "PR"),
            Achievement = s.SchoolRecords == 0 ? null : $"{Count(s.SchoolRecords, "school record")} set{SinceBroken(s)}"
        }).ToList();
        return page;
    }

    /// <summary>One sentence: records held (or all-time places), the biggest improvement, and how many personal records.</summary>
    private static string Lede(AthleteWrapViewModel wrap, bool countPrs, bool onTeam)
    {
        var parts = new List<string>();
        var endsWithOwnSpan = false;
        if (wrap.SchoolRecords > 0) parts.Add(wrap.SchoolRecords == 1 ? "a school record" : $"{NumberWord(wrap.SchoolRecords)} school records");
        else if (wrap.TopTenEvents > 0) parts.Add(wrap.TopTenEvents == 1 ? "a mark in the all-time top 10" : $"{NumberWord(wrap.TopTenEvents)} marks in the all-time top 10");

        if (wrap.Improvements.FirstOrDefault() is { } jump)
        {
            var name = LowerFirst(EventLabel(jump.EventName, jump.Environment));
            var gain = jump.IsField ? $"{Length(jump.Gain)} added in the {name}" : $"{TimeGap(jump.Gain)} taken off the {name}";
            // The sentence ends with the length of the career. A gain that came faster than that has to say so itself.
            parts.Add(jump.Seasons == wrap.Seasons ? gain : $"{gain} in {Seasons(jump.Seasons)}");
            endsWithOwnSpan = jump.Seasons != wrap.Seasons;
        }

        if (countPrs && wrap.PRs > 0)
        {
            endsWithOwnSpan = false;
            parts.Add(wrap.PRs == 1 ? "a personal record" : $"{NumberWord(wrap.PRs)} personal records");
        }
        else if (parts.Count == 0) parts.Add(wrap.Results == 1 ? "one mark on file" : $"{NumberWord(wrap.Results)} marks on file");

        var career = endsWithOwnSpan ? "." : $" in {Seasons(wrap.Seasons)}{(onTeam ? " so far" : "")}.";
        return UpperFirst(parts.Count < 3 ? JoinNames(parts) : $"{string.Join(", ", parts.Take(parts.Count - 1))}, and {parts[^1]}") + career;
    }

    private static string Seasons(int n) => n == 1 ? "one season" : $"{NumberWord(n)} seasons";

    private static string SinceBroken(AthleteWrapSeason s) =>
        s.SchoolRecordsSinceBroken == 0 ? "" : s.SchoolRecordsSinceBroken == s.SchoolRecords ? ", since broken" : $", {NumberWord(s.SchoolRecordsSinceBroken)} since broken";

    /// <summary>Every all-time top 10 mark, however many, then the next best up to five. Records and places come first in the list.</summary>
    private static IEnumerable<AthleteBestViewModel> Top(List<AthleteBestViewModel> rows) =>
        rows.Take(Math.Max(BestsPerList, rows.Count(r => r.IsSchoolRecord || r.AllTimeRank is <= 10)));

    private static HomeRowViewModel Best(AthleteBestViewModel best) => new()
    {
        Href = EventHref(best.EventKey),
        Name = best.Name,
        Detail = best.Note == null || best.NoteIsAchievement ? best.Detail : $"{best.Detail}, {best.Note}",
        Mark = best.Mark,
        Achievement = best.NoteIsAchievement ? best.Note : null
    };

    private static string Length(double inches) => inches >= 12 ? Inches(inches) : ShortInches(inches);

    private static string Text(int n) => n.ToString("N0", CultureInfo.InvariantCulture);

    private static HomeCountViewModel? Number(int n, string label) => n == 0 ? null : new HomeCountViewModel(Text(n), n == 1 ? label : $"{label}s");
}
