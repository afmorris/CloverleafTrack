using CloverleafTrack.Models;

namespace CloverleafTrack.Services.Interfaces;

public interface ISeasonService
{
    /// <summary>The year this team's seniors graduate. See <see cref="ClassYearCalculator.TeamYear"/>.</summary>
    Task<int> GetCurrentSeasonAsync();
    Task<Season?> GetSeasonAsync(string name);

    /// <summary>Names of the seasons with at least one mark, newest first: the ones whose wrap has something to show.</summary>
    Task<List<string>> GetSeasonNamesWithResultsAsync();
}
