using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using FluentAssertions;
using Moq;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class MeetServiceTests
{
    private readonly Mock<IMeetRepository> _mockRepo;
    private readonly Mock<IMeetPlacingRepository> _mockPlacingRepo;
    private readonly MeetService _service;

    public MeetServiceTests()
    {
        _mockRepo = new Mock<IMeetRepository>();
        _mockPlacingRepo = new Mock<IMeetPlacingRepository>();
        _mockPlacingRepo.Setup(r => r.GetForMeetAsync(It.IsAny<int>()))
                        .ReturnsAsync(new List<MeetPlacing>());
        _mockRepo.Setup(r => r.GetTeamResultsForMeetsAsync(It.IsAny<List<int>>()))
                 .ReturnsAsync(new List<MeetTeamResult>());
        _service = new MeetService(_mockRepo.Object, _mockPlacingRepo.Object);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static Meet BuildMeet(int id = 1, string name = "Spring Invitational") => new()
    {
        Id = id,
        Name = name,
        Date = new DateTime(2024, 3, 15),
        Environment = Environment.Outdoor,
        HandTimed = false,
        Location = new Location { Name = "Central Stadium", City = "Springfield", State = "IL" },
        Season = new Season
        {
            Id = 1, Name = "2023-2024",
            StartDate = new DateTime(2024, 1, 1),
            EndDate = new DateTime(2024, 6, 1)
        }
    };

    private static MeetPerformanceDto BuildPerf(
        int eventId,
        string eventName,
        Gender gender,
        EventCategory category = EventCategory.Sprints,
        EventType eventType = EventType.Running,
        int sortOrder = 10,
        double? timeSeconds = 11.5,
        double? distanceInches = null,
        bool pr = false,
        bool sr = false,
        int? allTimeRank = null,
        string athleteName = "Jane Doe",
        double? previousBest = null,
        bool srAtTime = false) => new()
    {
        PerformanceId = eventId,
        EventId = eventId,
        EventName = eventName,
        EventGender = gender,
        EventCategory = category,
        EventType = eventType,
        EventSortOrder = sortOrder,
        TimeSeconds = timeSeconds,
        DistanceInches = distanceInches,
        PersonalBest = pr,
        PRAtTime = pr,
        PreviousBest = previousBest,
        SRAtTime = srAtTime,
        SchoolRecord = sr,
        AllTimeRank = allTimeRank,
        AthleteName = athleteName
    };

    private void SetupMeetDetails(Meet meet, List<MeetPerformanceDto> performances, int uniqueAthletes = 10)
    {
        _mockRepo.Setup(r => r.GetMeetBasicInfoBySlugAsync(It.IsAny<string>())).ReturnsAsync(meet);
        _mockRepo.Setup(r => r.GetPerformancesForMeetAsync(meet.Id)).ReturnsAsync(performances);
        _mockRepo.Setup(r => r.GetUniqueAthleteCountForMeetAsync(meet.Id)).ReturnsAsync(uniqueAthletes);
        _mockRepo.Setup(r => r.GetParticipantsForMeetAsync(meet.Id)).ReturnsAsync(new List<MeetParticipant>());
    }

    // -------------------------------------------------------------------------
    // GetMeetDetailsAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetMeetDetailsAsync_ReturnsNull_WhenSlugNotFound()
    {
        _mockRepo.Setup(r => r.GetMeetBasicInfoBySlugAsync(It.IsAny<string>()))
            .ReturnsAsync((Meet?)null);

        var result = await _service.GetMeetDetailsAsync("nonexistent-meet");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetMeetDetailsAsync_ReturnsMeetName()
    {
        var meet = BuildMeet(name: "Regional Championships");
        SetupMeetDetails(meet, new List<MeetPerformanceDto>());

        var result = await _service.GetMeetDetailsAsync("regional-championships");

        result!.Name.Should().Be("Regional Championships");
    }

    [Fact]
    public async Task GetMeetDetailsAsync_ReturnsLocationInfo()
    {
        var meet = BuildMeet();
        SetupMeetDetails(meet, new List<MeetPerformanceDto>());

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.LocationName.Should().Be("Central Stadium");
        result.LocationCity.Should().Be("Springfield");
        result.LocationState.Should().Be("IL");
    }

    [Fact]
    public async Task GetMeetDetailsAsync_CountsPRsCorrectly()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male, pr: true),
            BuildPerf(2, "200m", Gender.Male, pr: false),
            BuildPerf(3, "100m", Gender.Female, pr: true),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.TotalPRs.Should().Be(2);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_PRAtTime_ShowsPreviousBest_AndDebutHasNone()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male, timeSeconds: 11.5, pr: true, previousBest: 11.9),
            BuildPerf(2, "Long Jump", Gender.Male, EventCategory.Jumps, EventType.Field, timeSeconds: null, distanceInches: 200, pr: true, previousBest: 190),
            BuildPerf(3, "200m", Gender.Male, pr: true),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var all = result!.BoysEvents.SelectMany(g => g.Performances).ToList();
        all.Should().OnlyContain(p => p.IsPersonalBest);
        all.Select(p => p.PreviousBest).Should().BeEquivalentTo(new string?[] { "11.90", "15' 10\"", null });
    }

    [Fact]
    public async Task GetMeetDetailsAsync_SRAtTime_IsWasSchoolRecordOnlyWhenNoLongerTheRecord()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male, srAtTime: true, allTimeRank: 3),   // broke the record then, beaten since
            BuildPerf(2, "200m", Gender.Male, srAtTime: true, allTimeRank: 1),   // still the record
            BuildPerf(3, "400m", Gender.Male, allTimeRank: 4),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var byEvent = result!.BoysEvents.ToDictionary(g => g.EventName, g => g.Performances.Single());
        byEvent["100m"].WasSchoolRecord.Should().BeTrue();
        byEvent["100m"].IsSchoolRecord.Should().BeFalse();
        byEvent["200m"].IsSchoolRecord.Should().BeTrue();
        byEvent["200m"].WasSchoolRecord.Should().BeFalse();
        byEvent["400m"].WasSchoolRecord.Should().BeFalse();
        result.TotalSchoolRecords.Should().Be(2);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_IncludesMedleyRelaysWhoseNamesLackRelayOr4x()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "800M Sprint Medley", Gender.Female, EventCategory.Relays, EventType.RunningRelay, athleteName: "A|~|B|~|C|~|D")
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.GirlsEvents.Should().ContainSingle(g => g.EventName == "800M Sprint Medley");
    }

    [Fact]
    public async Task GetMeetDetailsAsync_CountsSchoolRecordsCorrectly()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male, allTimeRank: 1),
            BuildPerf(2, "200m", Gender.Female, allTimeRank: 1),
            BuildPerf(3, "400m", Gender.Male, allTimeRank: 2),  // rank 2, not a school record
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.TotalSchoolRecords.Should().Be(2);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_SplitsBoysAndGirlsPerformances()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male),
            BuildPerf(2, "100m", Gender.Female),
            BuildPerf(3, "200m", Gender.Female),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.BoysEvents.Should().HaveCount(1);   // 100m boys
        result.GirlsEvents.Should().HaveCount(2);   // 100m and 200m girls
        result.MixedEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMeetDetailsAsync_PutsMixedGenderPerformancesInMixedEvents()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "4x400m Relay", Gender.Mixed, EventCategory.Relays, EventType.RunningRelay),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.MixedEvents.Should().HaveCount(1);
        result.HasMixedEvents.Should().BeTrue();
        result.BoysEvents.Should().BeEmpty();
        result.GirlsEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMeetDetailsAsync_ComputesImpactSummaryCounts_FromMappedPerformanceRows()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(1, "100m", Gender.Male, pr: true, allTimeRank: 1),
            BuildPerf(2, "200m", Gender.Male, allTimeRank: 5),
            BuildPerf(3, "400m", Gender.Female, allTimeRank: 11),
            BuildPerf(4, "800m", Gender.Female),
        };
        performances[0].SeasonBest = true;
        performances[1].SeasonBest = true;
        SetupMeetDetails(meet, performances);
        _mockPlacingRepo.Setup(r => r.GetForMeetAsync(meet.Id))
            .ReturnsAsync(new List<MeetPlacing>
            {
                new() { MeetId = meet.Id, PerformanceId = 2, Place = 1, FullPoints = 5, SplitPoints = 5 }
            });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.TopTenAllTimeCount.Should().Be(2);
        result.SeasonBestCount.Should().Be(2);
        result.PlacingCount.Should().Be(1);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_ReportsUniqueAthleteCount()
    {
        var meet = BuildMeet();
        SetupMeetDetails(meet, new List<MeetPerformanceDto>(), uniqueAthletes: 42);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.UniqueAthletes.Should().Be(42);
    }

    // -------------------------------------------------------------------------
    // Event ordering within BuildOrderedEventGroups
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetMeetDetailsAsync_OrdersSprints_BeforeDistance()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(2, "1600m", Gender.Male, EventCategory.Distance, sortOrder: 20),
            BuildPerf(1, "100m",  Gender.Male, EventCategory.Sprints,  sortOrder: 10),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.BoysEvents[0].EventName.Should().Be("100m");
        result.BoysEvents[1].EventName.Should().Be("1600m");
    }

    [Fact]
    public async Task GetMeetDetailsAsync_PlacesRunningRelays_AfterHurdles_BeforeJumps()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(4, "High Jump",     Gender.Male, EventCategory.Jumps,    EventType.Field,        sortOrder: 40, timeSeconds: null, distanceInches: 72),
            BuildPerf(3, "4x100m Relay",  Gender.Male, EventCategory.Relays,   EventType.RunningRelay, sortOrder: 30),
            BuildPerf(2, "110m Hurdles",  Gender.Male, EventCategory.Hurdles,  EventType.Running,      sortOrder: 20),
            BuildPerf(1, "100m",          Gender.Male, EventCategory.Sprints,  EventType.Running,      sortOrder: 10),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var names = result!.BoysEvents.Select(e => e.EventName).ToList();
        names.IndexOf("100m").Should().BeLessThan(names.IndexOf("110m Hurdles"));
        names.IndexOf("110m Hurdles").Should().BeLessThan(names.IndexOf("4x100m Relay"));
        names.IndexOf("4x100m Relay").Should().BeLessThan(names.IndexOf("High Jump"));
    }

    [Fact]
    public async Task GetMeetDetailsAsync_PlacesThrows_AfterJumps()
    {
        var meet = BuildMeet();
        var performances = new List<MeetPerformanceDto>
        {
            BuildPerf(2, "Shot Put",  Gender.Male, EventCategory.Throws, EventType.Field, sortOrder: 20, timeSeconds: null, distanceInches: 480),
            BuildPerf(1, "High Jump", Gender.Male, EventCategory.Jumps,  EventType.Field, sortOrder: 10, timeSeconds: null, distanceInches: 72),
        };
        SetupMeetDetails(meet, performances);

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var names = result!.BoysEvents.Select(e => e.EventName).ToList();
        names.IndexOf("High Jump").Should().BeLessThan(names.IndexOf("Shot Put"));
    }

    // -------------------------------------------------------------------------
    // GetMeetsIndexAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetMeetsIndexAsync_ReturnsTotalMeetCount()
    {
        var season = new Season { Id = 1, Name = "2023-2024", StartDate = new DateTime(2024, 1, 1), EndDate = new DateTime(2024, 6, 1) };
        var location = new Location { Name = "Stadium", City = "Springfield", State = "IL" };
        var meets = new List<Meet>
        {
            new() { Id = 1, Name = "Meet A", Date = new DateTime(2024, 2, 1), SeasonId = 1, Season = season, Location = location },
            new() { Id = 2, Name = "Meet B", Date = new DateTime(2024, 3, 1), SeasonId = 1, Season = season, Location = location },
        };

        _mockRepo.Setup(r => r.GetAllMeetsWithStatsAsync()).ReturnsAsync(meets);

        var result = await _service.GetMeetsIndexAsync();

        result.TotalMeets.Should().Be(2);
    }

    [Fact]
    public async Task GetMeetsIndexAsync_GroupsMeetsBySeason()
    {
        var season1 = new Season { Id = 1, Name = "2022-2023", StartDate = new DateTime(2023, 1, 1), EndDate = new DateTime(2023, 6, 1) };
        var season2 = new Season { Id = 2, Name = "2023-2024", StartDate = new DateTime(2024, 1, 1), EndDate = new DateTime(2024, 6, 1) };
        var location = new Location { Name = "Stadium", City = "Springfield", State = "IL" };
        var meets = new List<Meet>
        {
            new() { Id = 1, Name = "Old Meet",    Date = new DateTime(2023, 3, 1), SeasonId = 1, Season = season1, Location = location },
            new() { Id = 2, Name = "New Meet A",  Date = new DateTime(2024, 2, 1), SeasonId = 2, Season = season2, Location = location },
            new() { Id = 3, Name = "New Meet B",  Date = new DateTime(2024, 3, 1), SeasonId = 2, Season = season2, Location = location },
        };

        _mockRepo.Setup(r => r.GetAllMeetsWithStatsAsync()).ReturnsAsync(meets);

        var result = await _service.GetMeetsIndexAsync();

        result.TotalSeasons.Should().Be(2);
        result.Seasons.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetMeetsIndexAsync_OrdersSeasons_MostRecentFirst()
    {
        var season1 = new Season { Id = 1, Name = "2022-2023", StartDate = new DateTime(2023, 1, 1), EndDate = new DateTime(2023, 6, 1) };
        var season2 = new Season { Id = 2, Name = "2023-2024", StartDate = new DateTime(2024, 1, 1), EndDate = new DateTime(2024, 6, 1) };
        var location = new Location { Name = "Stadium", City = "Springfield", State = "IL" };
        var meets = new List<Meet>
        {
            new() { Id = 1, Name = "Old Meet", Date = new DateTime(2023, 3, 1), SeasonId = 1, Season = season1, Location = location },
            new() { Id = 2, Name = "New Meet", Date = new DateTime(2024, 3, 1), SeasonId = 2, Season = season2, Location = location },
        };

        _mockRepo.Setup(r => r.GetAllMeetsWithStatsAsync()).ReturnsAsync(meets);

        var result = await _service.GetMeetsIndexAsync();

        result.Seasons[0].SeasonName.Should().Be("2023-2024");
        result.Seasons[1].SeasonName.Should().Be("2022-2023");
    }

    [Fact]
    public async Task GetMeetsIndexAsync_OrdersMeetsWithinSeason_AscendingByDate()
    {
        var season = new Season { Id = 1, Name = "2023-2024", StartDate = new DateTime(2024, 1, 1), EndDate = new DateTime(2024, 6, 1) };
        var location = new Location { Name = "Stadium", City = "Springfield", State = "IL" };
        var meets = new List<Meet>
        {
            new() { Id = 2, Name = "Later Meet",   Date = new DateTime(2024, 4, 1), SeasonId = 1, Season = season, Location = location },
            new() { Id = 1, Name = "Earlier Meet", Date = new DateTime(2024, 2, 1), SeasonId = 1, Season = season, Location = location },
        };

        _mockRepo.Setup(r => r.GetAllMeetsWithStatsAsync()).ReturnsAsync(meets);

        var result = await _service.GetMeetsIndexAsync();

        var meetNames = result.Seasons[0].Meets.Select(m => m.Name).ToList();
        meetNames[0].Should().Be("Earlier Meet");
        meetNames[1].Should().Be("Later Meet");
    }

    [Fact]
    public async Task GetMeetsIndexAsync_ReadsATeamResultByWhatItHolds_NotByMeetType()
    {
        // Dual is the default meet type, so older invitationals have it: 167 points and 1st of 9 is not a loss.
        var season = new Season { Id = 1, Name = "2023-2024", StartDate = new DateTime(2023, 12, 1), EndDate = new DateTime(2024, 6, 30) };
        var meet = new Meet { Id = 1, Name = "Twilight Invitational", Date = new DateTime(2024, 5, 3), SeasonId = 1, Season = season, Location = new Location { Name = "Stadium" }, MeetType = MeetType.Dual };
        _mockRepo.Setup(r => r.GetAllMeetsWithStatsAsync()).ReturnsAsync(new List<Meet> { meet });
        _mockRepo.Setup(r => r.GetRecordEventCountsBySeasonAsync()).ReturnsAsync(new Dictionary<int, int> { [1] = 3 });
        _mockRepo.Setup(r => r.GetTeamResultsForMeetsAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<MeetTeamResult> { new() { MeetId = 1, Gender = Gender.Male, OurScore = 167, Place = 1, FieldSize = 9 } });

        var result = await _service.GetMeetsIndexAsync();

        result.Seasons[0].Meets[0].TeamResult!.Entries[0].Label.Should().Be("Boys 1st of 9");
        result.Seasons[0].SchoolRecordEvents.Should().Be(3);
    }

    [Theory]
    [InlineData(104.72999999999999, "1:44.73")]
    [InlineData(53.58, "53.58")]
    [InlineData(103.59999999999999, "1:43.60")]
    public async Task GetMeetDetailsAsync_RoundsTimes_InsteadOfCuttingThem(double stored, string shown)
    {
        SetupMeetDetails(BuildMeet(), new List<MeetPerformanceDto> { BuildPerf(6, "800M", Gender.Female, timeSeconds: stored) });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.GirlsEvents[0].Performances[0].Performance.Should().Be(shown);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_AddsAllTimePlacesToRelays()
    {
        var meet = BuildMeet();
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { BuildPerf(5, "4x100M Relay", Gender.Female, EventCategory.Relays, EventType.RunningRelay, athleteName: "A A|~|B B"), BuildPerf(6, "200M", Gender.Female) });
        _mockRepo.Setup(r => r.GetRelayRanksForMeetAsync(meet.Id)).ReturnsAsync(new Dictionary<int, int> { [5] = 4 });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.TopTenAllTimeCount.Should().Be(1, "a relay's all-time place counts, as in the page's first sentence");
        result.GirlsEvents.SelectMany(e => e.Performances).ToDictionary(p => p.PerformanceId, p => p.RelayRank).Should().Equal(new Dictionary<int, int?> { [6] = null, [5] = 4 });
    }

    // -------------------------------------------------------------------------
    // Attempt series wiring — field-event attempt series (issue #12)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetMeetDetailsAsync_Performance_HasNoAttemptSeries_WhenNoneRecorded()
    {
        // Silent-by-default: a performance with no PerformanceAttempts rows must render
        // identically to today on the meet recap page.
        var meet = BuildMeet();
        var perf = BuildPerf(1, "Shot Put", Gender.Male, EventCategory.Throws, EventType.Field, distanceInches: 480);
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { perf });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var vm = result!.BoysEvents.Single().Performances.Single();
        vm.AttemptSeries.HasAttempts.Should().BeFalse();
    }

    [Fact]
    public async Task GetMeetDetailsAsync_Performance_HasAttemptSeries_WhenAttemptsRecorded()
    {
        var mockAttemptRepo = new Mock<IPerformanceAttemptRepository>();
        var serviceWithAttempts = new MeetService(_mockRepo.Object, _mockPlacingRepo.Object, mockAttemptRepo.Object);

        var meet = BuildMeet();
        var perf = BuildPerf(1, "Shot Put", Gender.Male, EventCategory.Throws, EventType.Field, distanceInches: 480);
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { perf });
        mockAttemptRepo.Setup(r => r.GetAttemptsForPerformancesAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<PerformanceAttempt>
            {
                new() { PerformanceId = 1, AttemptNumber = 1, DistanceInches = 460 },
                new() { PerformanceId = 1, AttemptNumber = 2, IsPass = true },
                new() { PerformanceId = 1, AttemptNumber = 3, DistanceInches = 480 },
            });

        var result = await serviceWithAttempts.GetMeetDetailsAsync("spring-invitational");

        var vm = result!.BoysEvents.Single().Performances.Single();
        vm.AttemptSeries.HasAttempts.Should().BeTrue();
        vm.AttemptSeries.ValidAttemptCount.Should().Be(2);
        vm.AttemptSeries.Attempts.Single(a => a.IsBest).DistanceInches.Should().Be(480);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_Performance_HasRoundSeries_WhenRoundsRecorded()
    {
        var mockRoundRepo = new Mock<IPerformanceRoundRepository>();
        var service = new MeetService(_mockRepo.Object, _mockPlacingRepo.Object, null, null, mockRoundRepo.Object);

        var meet = BuildMeet();
        var perf = BuildPerf(1, "100 Meter Dash", Gender.Male, EventCategory.Sprints, EventType.Running, timeSeconds: 10.94);
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { perf });
        mockRoundRepo.Setup(r => r.GetRoundsForPerformancesAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<PerformanceRound>
            {
                new() { PerformanceId = 1, Round = 1, TimeSeconds = 11.08 },
                new() { PerformanceId = 1, Round = 3, TimeSeconds = 10.94 },
            });

        var result = await service.GetMeetDetailsAsync("spring-invitational");

        var vm = result!.BoysEvents.Single().Performances.Single();
        vm.RoundSeries.HasRounds.Should().BeTrue();
        vm.RoundSeries.Rounds.Single(r => r.IsBest).Round.Should().Be(3);
    }

    [Fact]
    public async Task GetMeetDetailsAsync_NoMarkResult_ShowsAbbreviation_HasNoRawValue_AndIsNotCountedAsAMark()
    {
        var meet = BuildMeet();
        var mark = BuildPerf(1, "Discus", Gender.Female, EventCategory.Throws, EventType.Field, timeSeconds: null, distanceInches: 900, athleteName: "Jane Doe");
        var nm = BuildPerf(1, "Discus", Gender.Female, EventCategory.Throws, EventType.Field, timeSeconds: null, distanceInches: null, athleteName: "Addi Reho");
        nm.PerformanceId = 2;
        nm.ResultStatus = ResultStatus.NoMark;
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { mark, nm });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        var rows = result!.GirlsEvents.Single().Performances;
        var row = rows.Single(p => p.AthleteName == "Addi Reho");
        row.Performance.Should().Be("NM");
        row.HasMark.Should().BeFalse();
        row.RawValue.Should().BeNull();
        row.IsPersonalBest.Should().BeFalse();
        rows.Single(p => p.AthleteName == "Jane Doe").HasMark.Should().BeTrue();
        result.TotalPerformances.Should().Be(1, "a no-mark result is not a mark");
    }

    [Fact]
    public async Task GetMeetDetailsAsync_Performance_HasNoRoundSeries_WhenNoneRecorded()
    {
        var meet = BuildMeet();
        var perf = BuildPerf(1, "100 Meter Dash", Gender.Male, EventCategory.Sprints, EventType.Running, timeSeconds: 10.94);
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { perf });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.BoysEvents.Single().Performances.Single().RoundSeries.HasRounds.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://www.athletic.net/TrackAndField/meet/637822", "https://www.athletic.net/TrackAndField/meet/637822")]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("ftp://example.com/results", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public async Task GetMeetDetailsAsync_OfficialResultsUrl_IsOnlyPassedThroughForHttpLinks(string? stored, string? expected)
    {
        var meet = BuildMeet();
        meet.OfficialResultsUrl = stored;
        SetupMeetDetails(meet, new List<MeetPerformanceDto> { BuildPerf(1, "100M", Gender.Male, EventCategory.Sprints, EventType.Running, timeSeconds: 11.2) });

        var result = await _service.GetMeetDetailsAsync("spring-invitational");

        result!.OfficialResultsUrl.Should().Be(expected);
    }
}
