using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Services.Interfaces;

namespace CloverleafTrack.Services;

public class SeasonService(ISeasonRepository seasonRepository, ISeasonWrapRepository wrapRepository) : ISeasonService
{
    public async Task<int> GetCurrentSeasonAsync()
    {
        var allSeasons = await seasonRepository.GetAllAsync();
        var currentSeason = allSeasons.FirstOrDefault(s => s.IsCurrentSeason);

        if (currentSeason == null)
        {
            throw new InvalidOperationException("No current season found.");
        }

        return ClassYearCalculator.TeamYear(currentSeason, DateTime.Today);
    }

    public Task<Season?> GetSeasonAsync(string name) => seasonRepository.GetByNameAsync(name);

    public async Task<List<string>> GetSeasonNamesWithResultsAsync()
    {
        var withMarks = (await wrapRepository.GetSeasonIdsWithMarksAsync()).ToHashSet();
        return (await seasonRepository.GetAllAsync()).Where(s => withMarks.Contains(s.Id)).OrderByDescending(s => s.StartDate).Select(s => s.Name).ToList();
    }
}
