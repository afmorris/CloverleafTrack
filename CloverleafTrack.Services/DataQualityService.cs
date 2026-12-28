using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Admin.DataQuality;

namespace CloverleafTrack.Services;

/// <summary>Gathers the data and the approved season recaps for <see cref="DataQualityReportBuilder"/>. Reads only.</summary>
public class DataQualityService(
    IDataQualityRepository repository,
    ISeasonSummaryRepository seasonSummaries, ISeasonSummaryService seasonSummaryService,
    IAdminSeasonRepository seasonRepository) : IDataQualityService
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

        var seasons = (await seasonRepository.GetAllAsync()).ToDictionary(s => s.Id);
        foreach (var s in (await seasonSummaries.GetAllAsync()).Where(s => s.Status == SummaryStatus.Approved))
            Add($"{seasons[s.SeasonId].Name} season", s.SummaryText, await seasonSummaryService.GetFactSheetAsync(s.SeasonId), $"/Admin/SeasonSummaries#season-{s.SeasonId}");
        return stale;
    }
}
