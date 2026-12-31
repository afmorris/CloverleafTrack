using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using FluentAssertions;
using Moq;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class LeaderboardServiceTests
{
    private readonly Mock<ILeaderboardRepository> _mockRepo;
    private readonly Mock<ISeasonRepository> _mockSeasonRepo;
    private readonly LeaderboardService _service;

    public LeaderboardServiceTests()
    {
        _mockRepo = new Mock<ILeaderboardRepository>();
        _mockSeasonRepo = new Mock<ISeasonRepository>();
        // Default: no seasons configured — scope resolution falls back to all-time behavior
        // and SeasonOptions/CurrentSeasonId stay empty/null unless a test overrides this.
        _mockSeasonRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Season>());
        _service = new LeaderboardService(_mockRepo.Object, _mockSeasonRepo.Object);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static LeaderboardDto BuildDto(
        int eventId,
        string eventName,
        string eventKey,
        Gender gender,
        Environment environment,
        EventCategory category = EventCategory.Sprints,
        EventType eventType = EventType.Running,
        int sortOrder = 10,
        double? timeSeconds = 11.5,
        double? distanceInches = null,
        string firstName = "Jane",
        string lastName = "Doe") => new()
    {
        EventId = eventId,
        EventName = eventName,
        EventKey = eventKey,
        EventCategory = category,
        EventCategorySortOrder = (int)category,
        EventSortOrder = sortOrder,
        EventType = eventType,
        Gender = gender,
        Environment = environment,
        TimeSeconds = timeSeconds,
        DistanceInches = distanceInches,
        AthleteFirstName = firstName,
        AthleteLastName = lastName,
        MeetDate = new DateTime(2024, 3, 15),
        MeetName = "Spring Invitational",
        PerformanceId = 1
    };

    // -------------------------------------------------------------------------
    // GetLeaderboardAsync — gender/environment partitioning
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetLeaderboardAsync_SeparatesBoysAndGirls()
    {
        var performances = new List<LeaderboardDto>
        {
            BuildDto(1, "100m", "100m", Gender.Male,   Environment.Outdoor),
            BuildDto(2, "100m", "100m", Gender.Female, Environment.Outdoor),
        };
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync(performances);

        var result = await _service.GetLeaderboardAsync();

        result.BoysOutdoor.Should().NotBeEmpty();
        result.GirlsOutdoor.Should().NotBeEmpty();
        result.MixedOutdoor.Should().BeEmpty();
    }

    [Fact]
    public async Task GetLeaderboardAsync_SeparatesOutdoorAndIndoor()
    {
        var performances = new List<LeaderboardDto>
        {
            BuildDto(1, "100m", "100m-outdoor", Gender.Male, Environment.Outdoor),
            BuildDto(2, "100m", "100m-indoor",  Gender.Male, Environment.Indoor),
        };
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync(performances);

        var result = await _service.GetLeaderboardAsync();

        result.BoysOutdoor.Should().NotBeEmpty();
        result.BoysIndoor.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetLeaderboardAsync_PlacesMixedPerformances_InMixedList_NotBoysOrGirls()
    {
        var performances = new List<LeaderboardDto>
        {
            BuildDto(1, "4x400m Relay", "4x400m-relay", Gender.Mixed, Environment.Outdoor,
                EventCategory.Relays, EventType.RunningRelay),
        };
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync(performances);

        var result = await _service.GetLeaderboardAsync();

        result.MixedOutdoor.Should().NotBeEmpty();
        result.BoysOutdoor.Should().BeEmpty();
        result.GirlsOutdoor.Should().BeEmpty();
    }

    [Fact]
    public async Task GetLeaderboardAsync_ReturnsAllEmpty_WhenNoData()
    {
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync(new List<LeaderboardDto>());

        var result = await _service.GetLeaderboardAsync();

        result.BoysOutdoor.Should().BeEmpty();
        result.BoysIndoor.Should().BeEmpty();
        result.GirlsOutdoor.Should().BeEmpty();
        result.GirlsIndoor.Should().BeEmpty();
        result.MixedOutdoor.Should().BeEmpty();
        result.MixedIndoor.Should().BeEmpty();
    }

    [Fact]
    public async Task GetLeaderboardAsync_OrdersEvents_BySortOrder()
    {
        var performances = new List<LeaderboardDto>
        {
            BuildDto(2, "1600m", "1600m", Gender.Male, Environment.Outdoor, sortOrder: 20),
            BuildDto(1, "100m",  "100m",  Gender.Male, Environment.Outdoor, sortOrder: 10),
            BuildDto(3, "Shot Put", "shot-put", Gender.Male, Environment.Outdoor, sortOrder: 30,
                timeSeconds: null, distanceInches: 480),
        };
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync(performances);

        var result = await _service.GetLeaderboardAsync();

        var eventNames = result.BoysOutdoor.Select(e => e.EventName).ToList();
        eventNames.Should().ContainInOrder("100m", "1600m", "Shot Put");
    }

    // -------------------------------------------------------------------------
    // GetEventPageAsync (the page's rules are in EventPageBuilderTests)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetEventPageAsync_NoMarks_ReturnsNull()
    {
        _mockRepo.Setup(r => r.GetAllPerformancesForEventAsync("nothing")).ReturnsAsync([]);

        (await _service.GetEventPageAsync("nothing")).Should().BeNull();
    }

    [Fact]
    public async Task GetEventPageAsync_Individual_DoesNotAskForRelayData()
    {
        _mockRepo.Setup(r => r.GetAllPerformancesForEventAsync("100m")).ReturnsAsync(
            [new LeaderboardPerformanceDto { EventName = "100M", EventKey = "100m", Gender = Gender.Male, Environment = Environment.Outdoor, AthleteId = 1, AthleteFirstName = "A", AthleteLastName = "B", TimeSeconds = 11, MeetName = "2024 Meet", MeetDate = new DateTime(2024, 4, 1) }]);

        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync([]);

        (await _service.GetEventPageAsync("100m"))!.Title.Should().Be("Boys 100M");
        _mockRepo.Verify(r => r.GetRelayMembersForEventAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetEventPageAsync_Relay_AsksOnlyForTheRecordTeamsOwnMarks()
    {
        LeaderboardPerformanceDto Race(int id, double seconds, int year) => new() { PerformanceId = id, EventName = "4x400M Relay", EventKey = "r", Gender = Gender.Female, Environment = Environment.Outdoor, TimeSeconds = seconds, MeetName = "Meet", MeetDate = new DateTime(year, 5, 1) };
        _mockRepo.Setup(r => r.GetAllPerformancesForEventAsync("r")).ReturnsAsync([Race(1, 240, 2026), Race(2, 250, 2024), Race(3, 260, 2020)]);
        _mockRepo.Setup(r => r.GetRelayMembersForEventAsync("r")).ReturnsAsync(
            [new() { PerformanceId = 1, AthleteId = 10, LastName = "X" }, new() { PerformanceId = 2, AthleteId = 20, LastName = "Y" }, new() { PerformanceId = 3, AthleteId = 30, LastName = "Z" }]);
        _mockRepo.Setup(r => r.GetIndividualMarksAsync(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync([]);
        _mockRepo.Setup(r => r.GetTopPerformancePerEventAsync()).ReturnsAsync([]);

        await _service.GetEventPageAsync("r");

        _mockRepo.Verify(r => r.GetIndividualMarksAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.Order().SequenceEqual(new[] { 10, 20 }))), Times.Once);
    }
}
