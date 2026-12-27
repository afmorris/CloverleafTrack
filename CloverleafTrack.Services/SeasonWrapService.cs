using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Seasons;

namespace CloverleafTrack.Services;

public class SeasonWrapService(
    ISeasonRepository seasonRepository,
    ISeasonWrapRepository wrapRepository,
    IMeetService meetService,
    IScoringService scoringService,
    ISeasonSummaryRepository summaryRepository,
    IHomeRepository homeRepository) : ISeasonWrapService
{
    public async Task<SeasonWrapPageViewModel?> GetSeasonWrapPageAsync(string seasonName, DateTime today)
    {
        var wrap = await GetSeasonWrapAsync(seasonName);
        if (wrap == null) return null;

        var season = (await meetService.GetMeetsIndexAsync()).Seasons.FirstOrDefault(s => s.SeasonName == wrap.Name);
        return SeasonWrapPageBuilder.Build(wrap, season, await homeRepository.GetRecordBreaksAsync(wrap.Name), await wrapRepository.GetStatePlacesAsync(wrap.SeasonId), today);
    }

    public async Task<SeasonWrapViewModel?> GetSeasonWrapAsync(string seasonName)
    {
        var season = await seasonRepository.GetByNameAsync(seasonName);
        if (season == null) return null;

        var marks = await wrapRepository.GetMarksAsync(season.Id);
        var (previous, next) = await NeighboursAsync(season);
        if (marks.Count == 0)
        {
            var empty = SeasonWrapCalculator.Build(season, marks, [], [], new Dictionary<int, ViewModels.Meets.MeetScoreViewModel>(), null);
            empty.PreviousSeasonName = previous;
            empty.NextSeasonName = next;
            return empty;
        }

        var priors = await wrapRepository.GetPriorBestsAsync(season.Id, season.StartDate);
        var teamResults = await wrapRepository.GetTeamResultsAsync(season.Id);
        var meetScores = await meetService.GetMeetScoresAsync();
        var scoring = season.ScoringEnabled ? await scoringService.GetSeasonScoringAsync(season.Id) : null;

        var vm = SeasonWrapCalculator.Build(season, marks, priors, teamResults, meetScores, scoring);
        // The meets index knows about meets where nobody has a mark, so the poster and share card say the same number as the page.
        // The current season stays "current" until the next one is set up, so whether it is over comes from the meets too.
        if ((await meetService.GetMeetsIndexAsync()).Seasons.FirstOrDefault(s => s.SeasonName == season.Name) is { } listed)
        {
            vm.Meets = MeetsPageBuilder.CountMeets(listed.Meets.Where(m => !MeetsPageBuilder.IsUpcoming(m, DateTime.Today)));
            vm.InProgress = vm.InProgress && !HomePageBuilder.IsOver(listed, DateTime.Today);
        }

        vm.PreviousSeasonName = previous;
        vm.NextSeasonName = next;
        vm.SummaryText = PageText.StandardDistances(await summaryRepository.GetApprovedTextAsync(season.Id));
        return vm;
    }

    /// <summary>The closest older and newer seasons that have results (so the links never lead to an empty wrap).</summary>
    private async Task<(string? Previous, string? Next)> NeighboursAsync(Models.Season season)
    {
        var withData = (await wrapRepository.GetSeasonIdsWithMarksAsync()).ToHashSet();
        var seasons = (await seasonRepository.GetAllAsync()).Where(s => withData.Contains(s.Id)).OrderBy(s => s.StartDate).ToList();
        return (seasons.LastOrDefault(s => s.StartDate < season.StartDate)?.Name, seasons.FirstOrDefault(s => s.StartDate > season.StartDate)?.Name);
    }
}
