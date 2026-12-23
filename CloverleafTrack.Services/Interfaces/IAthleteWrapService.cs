using CloverleafTrack.ViewModels.Athletes;

namespace CloverleafTrack.Services.Interfaces;

public interface IAthleteWrapService
{
    /// <summary>The career wrap for an athlete slug; null when no such athlete exists.</summary>
    Task<AthleteWrapViewModel?> GetAthleteWrapAsync(string slug);

    /// <summary>The same career, worded for its page.</summary>
    Task<AthleteWrapPageViewModel?> GetAthleteWrapPageAsync(string slug, DateTime today);
}
