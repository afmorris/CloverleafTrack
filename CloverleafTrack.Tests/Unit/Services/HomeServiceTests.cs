using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Services;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Meets;
using FluentAssertions;
using Moq;

namespace CloverleafTrack.Tests.Unit.Services;

public class HomeServiceTests
{
    private readonly Mock<IHomeRepository> _repository = new();
    private readonly Mock<IMeetService> _meets = new();

    public HomeServiceTests()
    {
        _meets.Setup(m => m.GetMeetsIndexAsync()).ReturnsAsync(new MeetsIndexViewModel
        {
            Seasons = [new SeasonMeetsViewModel { SeasonName = "2025-2026", StartDate = new DateTime(2025, 12, 1), EndDate = new DateTime(2026, 6, 30), Meets = [new() { Id = 7, Name = "2026 New London Dual", Slug = "2026-new-london-dual", Date = new DateTime(2026, 5, 5), PerformanceCount = 9 }] }]
        });
        _repository.Setup(r => r.GetLatestMeetAsync(It.IsAny<DateTime>())).ReturnsAsync(new LatestMeetDto { Id = 7, Name = "2026 New London Dual", Date = new DateTime(2026, 5, 5), SeasonName = "2025-2026" });
        _repository.Setup(r => r.GetRecordBreaksAsync("2025-2026")).ReturnsAsync([]);
        _repository.Setup(r => r.GetReturningTopTenAsync(It.IsAny<int>())).ReturnsAsync([]);
        _meets.Setup(m => m.GetMeetDetailsAsync("2026-new-london-dual")).ReturnsAsync(new MeetDetailsViewModel { Name = "2026 New London Dual", Date = new DateTime(2026, 5, 5) });
    }

    [Fact]
    public async Task RightAfterAMeet_ItLoadsThatMeet()
    {
        var page = await new HomeService(_repository.Object, _meets.Object).GetHomePageAsync(new DateTime(2026, 5, 7), null);

        page.ActionHref.Should().Be("/meets/2026-new-london-dual");
        _repository.Verify(r => r.GetReturningTopTenAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task MonthsLater_ItSkipsTheMeet_AndAsksForNextYearsTeam()
    {
        var page = await new HomeService(_repository.Object, _meets.Object).GetHomePageAsync(new DateTime(2026, 12, 23), null);

        page.ActionHref.Should().Be("/seasons/2025-2026/wrap");
        _meets.Verify(m => m.GetMeetDetailsAsync(It.IsAny<string>()), Times.Never);
        _repository.Verify(r => r.GetReturningTopTenAsync(2027));
    }

    [Fact]
    public async Task AnEmptyDatabase_StillGivesAPage()
    {
        _meets.Setup(m => m.GetMeetsIndexAsync()).ReturnsAsync(new MeetsIndexViewModel());
        _repository.Setup(r => r.GetLatestMeetAsync(It.IsAny<DateTime>())).ReturnsAsync((LatestMeetDto?)null);

        (await new HomeService(_repository.Object, _meets.Object).GetHomePageAsync(new DateTime(2026, 12, 23), null)).Heading.Should().Be("Cloverleaf track and field");
    }
}
