using CloverleafTrack.Services;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Leaderboard;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.Web.ShareCards;
using FluentAssertions;
using Moq;

namespace CloverleafTrack.Tests.Unit.Services;

/// <summary>A two-day meet is on the schedule as "… Day 1" and its last day, but it is one meet. Its site may not be known yet.</summary>
public class TwoDayMeetTests
{
    private static MeetListItemViewModel Meet(string name, string date, int marks = 0) => new()
    {
        Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-'), Date = DateTime.Parse(date), PerformanceCount = marks,
        LocationName = "Unknown Location", LocationCity = "Unknown", LocationState = "OH"
    };

    private static MeetsIndexViewModel Index => new()
    {
        Seasons =
        [
            new SeasonMeetsViewModel
            {
                SeasonName = "2026-2027", StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2027, 6, 30),
                Meets = [Meet("2027 New London Dual", "2027-05-05", 40), Meet("2027 District Track Meet Day 1", "2027-05-20"), Meet("2027 District Track Meet", "2027-05-22")]
            }
        ]
    };

    [Theory]
    [InlineData("2027-01-01", "2 meets this season. The first is")]
    [InlineData("2027-05-19", "1 down, 1 to go. Next is District, day 1 on May 20.")]
    [InlineData("2027-05-21", "1 down, 1 to go. Next is District on May 22.")]
    public void Meets_CountsItOnce_ButListsBothDays(string today, string lede)
    {
        var index = Index;
        if (today == "2027-01-01") index.Seasons[0].Meets.RemoveAt(0);
        if (today == "2027-01-01") index.Seasons[0].Meets.Insert(0, Meet("2027 New London Dual", "2027-05-05"));

        var page = MeetsPageBuilder.Build(index, DateTime.Parse(today));

        page.Lede.Should().StartWith(lede);
        page.Seasons[0].MeetCount.Should().Be("2 meets");
        page.Seasons[0].Months.SelectMany(m => m.Meets).Should().HaveCount(3);
    }

    [Fact]
    public void AFinishedFirstDay_PointsToTheLastDay() =>
        MeetsPageBuilder.Build(Index, new DateTime(2027, 5, 21)).Seasons[0].Months.SelectMany(m => m.Meets).Single(m => m.Name == "District, day 1").Detail.Should().Be("Results are with the final day");

    [Theory]
    [InlineData("2027-05-19", "The next meet is May 20.", "It’s the first day of the District meet.")]
    [InlineData("2027-05-21", "The next meet is May 22.", "It’s the District meet.")]
    public void Home_SaysWhichDayItIs(string today, string heading, string lede)
    {
        var page = HomePageBuilder.Build(new HomePageData { Index = Index, Latest = new() { SeasonName = "2026-2027", Date = new DateTime(2027, 5, 5) } }, DateTime.Parse(today));

        page.Heading.Should().Be(heading);
        page.Lede.Should().StartWith(lede);
    }

    [Fact]
    public void ASiteNotKnownYet_IsLeftOutOfSearchAndTheShareCard()
    {
        ShareCardFactory.ForMeet(new MeetDetailsViewModel { Name = "2027 District Track Meet", Date = new DateTime(2027, 5, 22), LocationName = "Unknown Location" }).Subtitle.Should().Be("May 22, 2027");

        var athletes = new Mock<IAthleteService>();
        athletes.Setup(a => a.GetActiveAthletesAsync(It.IsAny<int>())).ReturnsAsync([]);
        athletes.Setup(a => a.GetGraduatedAthletesAsync(It.IsAny<int>())).ReturnsAsync([]);
        var meets = new Mock<IMeetService>();
        meets.Setup(m => m.GetMeetsIndexAsync()).ReturnsAsync(Index);
        var leaderboard = new Mock<ILeaderboardService>();
        leaderboard.Setup(l => l.GetLeaderboardAsync()).ReturnsAsync(new LeaderboardViewModel());
        var seasons = new Mock<ISeasonService>();
        seasons.Setup(s => s.GetSeasonNamesWithResultsAsync()).ReturnsAsync([]);

        var records = new SearchService(athletes.Object, meets.Object, leaderboard.Object, seasons.Object).GetSearchIndexAsync().Result;

        records.Should().HaveCount(3).And.NotContain(r => r.ToString().Contains("Unknown"));
    }
}
