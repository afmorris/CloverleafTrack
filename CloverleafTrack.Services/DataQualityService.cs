using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Admin.DataQuality;

namespace CloverleafTrack.Services;

/// <summary>Gathers the data and the approved recaps for <see cref="DataQualityReportBuilder"/>. Reads only.</summary>
public class DataQualityService(
    IDataQualityRepository repository,
    IMeetSummaryRepository meetSummaries, IMeetSummaryService meetSummaryService,
    IAthleteSummaryRepository athleteSummaries, IAthleteSummaryService athleteSummaryService,
    ISeasonSummaryRepository seasonSummaries, ISeasonSummaryService seasonSummaryService,
    IAdminMeetRepository meetRepository, IAdminAthleteRepository athleteRepository, IAdminSeasonRepository seasonRepository) : IDataQualityService
{
    public async Task<DataQualityViewModel> GetReportAsync() => DataQualityReportBuilder.Build(await repository.GetAsync(), await StaleSummariesAsync());

    private async Task<List<DataQualityFindingViewModel>> StaleSummariesAsync()
    {
        var stale = new List<DataQualityFindingViewModel>();
        void Add(string what, string text, string? factSheet, string href)
        {
            var problems = SummaryFactCheck.Problems(text, factSheet);
            if (problems.Count > 0) stale.Add(new DataQualityFindingViewModel(what, string.Join(" ", problems), href));
        }

        foreach (var s in (await meetSummaries.GetAllAsync()).Where(s => s.Status == SummaryStatus.Approved))
        {
            var meet = await meetRepository.GetByIdAsync(s.MeetId);
            Add(meet?.Name ?? $"Meet {s.MeetId}", s.SummaryText, await meetSummaryService.GetFactSheetAsync(s.MeetId), $"/Admin/MeetSummaries?seasonId={meet?.SeasonId}#meet-{s.MeetId}");
        }
        var athletes = (await athleteRepository.GetAllAsync()).ToDictionary(a => a.Id);
        foreach (var s in (await athleteSummaries.GetAllAsync()).Where(s => s.Status == SummaryStatus.Approved))
        {
            var athlete = athletes[s.AthleteId];
            Add($"{athlete.FirstName} {athlete.LastName}", s.SummaryText, await athleteSummaryService.GetFactSheetAsync(s.AthleteId),
                $"/Admin/AthleteSummaries?graduationYear={athlete.GraduationYear}&includeAll=true#athlete-{s.AthleteId}");
        }
        var seasons = (await seasonRepository.GetAllAsync()).ToDictionary(s => s.Id);
        foreach (var s in (await seasonSummaries.GetAllAsync()).Where(s => s.Status == SummaryStatus.Approved))
            Add($"{seasons[s.SeasonId].Name} season", s.SummaryText, await seasonSummaryService.GetFactSheetAsync(s.SeasonId), $"/Admin/SeasonSummaries#season-{s.SeasonId}");
        return stale;
    }
}
