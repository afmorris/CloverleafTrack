using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Home;

namespace CloverleafTrack.Services;

public class HomeService(IHomeRepository homeRepository, IMeetService meetService) : IHomeService
{
    public async Task<HomePageViewModel> GetHomePageAsync(DateTime today, DateTime? firstPractice)
    {
        var index = await meetService.GetMeetsIndexAsync();
        var latest = HomePageBuilder.Pick(await homeRepository.GetLatestMeetsAsync(today));
        var recent = HomePageBuilder.IsRecent(latest, index, today);
        var slug = recent ? index.Seasons.SelectMany(s => s.Meets).FirstOrDefault(m => m.Id == latest!.Id)?.Slug : null;

        return HomePageBuilder.Build(new HomePageData
        {
            Index = index,
            Latest = latest,
            LatestDetails = slug == null ? null : await meetService.GetMeetDetailsAsync(slug),
            LatestSlug = slug,
            Records = latest == null ? [] : await homeRepository.GetRecordBreaksAsync(latest.SeasonName),
            Returning = recent ? [] : await homeRepository.GetReturningTopTenAsync(HomePageBuilder.GraduatingYear(today)),
            FirstPractice = firstPractice
        }, today);
    }
}
