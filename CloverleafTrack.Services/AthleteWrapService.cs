using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Athletes;

namespace CloverleafTrack.Services;

public class AthleteWrapService(IAthleteService athleteService, ISeasonService seasonService) : IAthleteWrapService
{
    public async Task<AthleteWrapViewModel?> GetAthleteWrapAsync(string slug) =>
        await DetailsAsync(slug) is { } details ? AthleteWrapCalculator.Build(details, slug.ToLowerInvariant()) : null;

    public async Task<AthleteWrapPageViewModel?> GetAthleteWrapPageAsync(string slug, DateTime today) =>
        await DetailsAsync(slug) is { } details ? AthleteWrapPageBuilder.Build(details, slug.ToLowerInvariant(), today) : null;

    private async Task<AthleteDetailsViewModel?> DetailsAsync(string slug) =>
        await athleteService.GetAthleteDetailsAsync(slug, await seasonService.GetCurrentSeasonAsync());
}
