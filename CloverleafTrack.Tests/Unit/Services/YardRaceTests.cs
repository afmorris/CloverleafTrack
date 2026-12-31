using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Leaderboard;
using CloverleafTrack.Web.ShareCards;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class YardRaceTests
{
    /// <summary>The same marks went through MileSplit's converter in December 2026 (440y 54.1 gave 53.79, 120y 15.6 gave 15.64 and so on).</summary>
    [Theory]
    [InlineData("440 Yards", 54.1, "about 53.8 for 400M")]
    [InlineData("220 Yards", 22.9, "about 22.8 for 200M")]
    [InlineData("880 Yards", 126.3, "about 2:05.6 for 800M")]
    [InlineData("Mile", 289.0, "about 4:47.3 for 1600M")]
    [InlineData("Two Mile", 651.5, "about 10:47.7 for 3200M")]
    [InlineData("120 Yard High Hurdles", 15.6, "about 15.6 for 110M hurdles")]
    [InlineData("330 Yard Hurdles", 40.0, "about 39.8 for 300M hurdles")]
    [InlineData("4x440 Yard Relay", 218.4, "about 3:37.1 for 4x400M relay")]
    [InlineData("880 Yards", 120.7, "about 2:00.0 for 800M")]
    [InlineData("100 Yards", 10.4, null)]
    [InlineData("180 Yard Low Hurdles", 23.0, null)]
    [InlineData("400M", 54.1, null)]
    public void About_IsTheSamePaceOverTheMetricDistance(string name, double seconds, string? expected) =>
        YardRaces.About(name, seconds).Should().Be(expected);

    [Theory]
    [InlineData("440 Yards", 54.1, "54.1")]
    [InlineData("Mile", 289.0, "4:49.0")]
    [InlineData("Mile", 299.99, "4:59.99")]
    [InlineData("440 Yards", 54.13, "54.13")]
    [InlineData("400M", 54.1, "54.10")]
    public void Time_KeepsTheTenthsItWasPrintedWith(string name, double seconds, string expected) => YardRaces.Time(name, seconds).Should().Be(expected);

    [Theory]
    [InlineData("100 Yards", true)]
    [InlineData("Mile", true)]
    [InlineData("4x110 Yard Relay", true)]
    [InlineData("1600M", false)]
    [InlineData("4x1600M Relay", false)]
    [InlineData("2K Steeple Chase", false)]
    public void YardRaces_AreKnownByName(string name, bool expected) => YardRaces.IsYardRace(name).Should().Be(expected);

    private static LeaderboardPerformanceDto Mark(int athlete, double seconds, string date, string name) => new()
    {
        PerformanceId = athlete, AthleteId = athlete, AthleteFirstName = "Ann", AthleteLastName = $"Lee{athlete}", EventName = name, EventKey = "BOYS_OUTDOOR_440Y",
        Gender = Gender.Male, Environment = Environment.Outdoor, GraduationYear = 1974, TimeSeconds = seconds, MeetName = "1974 Triway Dual", MeetDate = DateTime.Parse(date), SeasonName = "1973-1974"
    };

    private static LeaderboardDto Best(string name, double seconds, EventCategory category = EventCategory.Sprints) => new()
    {
        EventName = name, EventKey = name.Replace(' ', '_').ToUpperInvariant(), EventCategory = category, EventType = EventType.Running, Gender = Gender.Male, Environment = Environment.Outdoor,
        AthleteId = 9, AthleteFirstName = "Bo", AthleteLastName = "Ray", TimeSeconds = seconds, MeetDate = new DateTime(2021, 5, 1), PerformanceId = 1
    };

    private static EventPageViewModel Page(string name, List<LeaderboardDto> records, params LeaderboardPerformanceDto[] marks) =>
        EventPageBuilder.Build(new EventPageData([.. marks]) { CurrentSeasonYear = 2027, Records = records });

    /// <summary>100M is too much longer than 100 yards for an "about" time, but each page still leads to the other.</summary>
    [Fact]
    public void EventPage_LinksThe100YardsAndThe100M_WithoutAConvertedTime()
    {
        var yards = Page("100 Yards", [Best("100M", 10.9)], Mark(1, 10.1, "1962-05-17", "100 Yards"));
        (yards.Record.YardNote, yards.Related!.Title, yards.Related.Rows.Single().Href).Should().Be((null, "The race that replaced it", "/events/100m"));
        yards.Lede.Should().Contain("8.6 meters shorter than the 100M");

        var metric = Page("100M", [Best("100 Yards", 10.1)], Mark(1, 10.9, "2021-04-16", "100M"));
        (metric.Related!.Title, metric.Related.Rows.Single().Mark).Should().Be(("Before 1980, in yards", "10.1"));
    }

    [Fact]
    public void EventPage_HasABestTime_NeverASchoolRecord_AndLinksToTheMetricRace()
    {
        var page = Page("440 Yards", [Best("400M", 50.1)], Mark(1, 54.1, "1974-04-16", "440 Yards"), Mark(2, 55, "1973-04-16", "440 Yards"), Mark(3, 56, "1972-04-16", "440 Yards"));

        page.Title.Should().Be("Boys 440 yards");
        page.Lede.Should().Be("Ann Lee1 has the best time on file, from 1974. This race is 2.3 meters longer than the 400M, which replaced it around 1980.");
        (page.Record.Mark, page.Record.YardNote, page.RecordLabel).Should().Be(("54.1", "About 53.8 for 400M", "Best on file"));
        page.History!.Title.Should().Be("How the best time fell");
        page.Top.Rows[0].Note.Should().Be("About 53.8 for 400M");
        var link = page.Related!.Rows.Single();
        (link.Href, link.Name, link.Mark).Should().Be(("/events/400m", "Boys 400M", "50.10"));
        ShareCardFactory.ForEvent(page).StatLabel.Should().StartWith("Best on file");
    }

    [Fact]
    public void MetricEventPage_LinksBackToTheYardRace_AndKeepsItsRecord()
    {
        var page = Page("400M", [Best("440 Yards", 54.1)], Mark(1, 50.1, "2021-04-16", "400M"));

        page.RecordLabel.Should().Be("School record");
        page.Related!.Title.Should().Be("Before 1980, in yards");
        page.Related.Rows.Single().Mark.Should().Be("54.1");
    }

    [Fact]
    public void RecordsPage_ListsYardRacesApartFromTheRecords()
    {
        var view = RecordsPageBuilder.Build([Best("440 Yards", 54.1), Best("400M", 50.1)], [], new DateTime(2027, 5, 1)).Views.Single();

        view.Groups.Select(g => g.Key).Should().Equal("sprints", "yards");
        view.Groups[1].List.Note.Should().Contain("not a school record");
        view.Groups[1].List.Rows.Single().Mark.Should().Be("54.1");
    }
}
