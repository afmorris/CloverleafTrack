using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Models.Helpers;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels;
using CloverleafTrack.ViewModels.Athletes;
using FluentAssertions;
using Moq;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class AthleteServiceTests
{
    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_OnlyReturnsActiveAthletes()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete
                        { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 1, Name = "Discus", EventCategory = EventCategory.Throws },
                    Performance = new Performance { DistanceInches = 144 }
                },
                new()
                {
                    Athlete = new Athlete
                        { Id = 2, FirstName = "John", LastName = "Smith", IsActive = false, GraduationYear = 2023 },
                    Event = new Event { Id = 2, Name = "100m", EventCategory = EventCategory.Sprints },
                    Performance = new Performance { TimeSeconds = 11.34 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(currentSeason: 2024);

        result.Should().ContainKey(EventCategory.Throws);
        result.Should().NotContainKey(EventCategory.Sprints);
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_ComputesBestDistancePR()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete
                        { Id = 1, FirstName = "Alice", LastName = "Smith", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 1, Name = "Shot Put", EventCategory = EventCategory.Throws },
                    Performance = new Performance { DistanceInches = 480 }
                },
                new()
                {
                    Athlete = new Athlete
                        { Id = 1, FirstName = "Alice", LastName = "Smith", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 1, Name = "Shot Put", EventCategory = EventCategory.Throws },
                    Performance = new Performance { DistanceInches = 510 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        var athlete = result[EventCategory.Throws].First();
        athlete.EventsInCategory.First().PersonalRecord.Should().Be("42-06.00");
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_RunningRelayAppearsInSprints()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 10, Name = "4x100m Relay", EventType = EventType.RunningRelay, EventCategory = EventCategory.Relays, SortOrder = 1 },
                    Performance = new Performance { TimeSeconds = 51.2 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        result.Should().ContainKey(EventCategory.Sprints);
        result.Should().NotContainKey(EventCategory.Relays);
        result[EventCategory.Sprints].Should().ContainSingle(a => a.FullName == "Jane Doe");
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_DistanceRunningRelayAppearsInDistance()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 11, Name = "Distance Medley Relay", EventType = EventType.RunningRelay, EventCategory = EventCategory.Relays, SortOrder = 1 },
                    Performance = new Performance { TimeSeconds = 745.0 }
                },
                new()
                {
                    Athlete = new Athlete { Id = 2, FirstName = "Bob", LastName = "Jones", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 12, Name = "4x800m Relay", EventType = EventType.RunningRelay, EventCategory = EventCategory.Relays, SortOrder = 2 },
                    Performance = new Performance { TimeSeconds = 520.0 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        result.Should().ContainKey(EventCategory.Distance);
        result.Should().NotContainKey(EventCategory.Relays);
        result[EventCategory.Distance].Should().HaveCount(2);
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_JumpRelayAppearsInJumps()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 13, Name = "Long Jump Relay", EventType = EventType.JumpRelay, EventCategory = EventCategory.Relays, SortOrder = 1 },
                    Performance = new Performance { DistanceInches = 192.0 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        result.Should().ContainKey(EventCategory.Jumps);
        result.Should().NotContainKey(EventCategory.Relays);
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_ThrowsRelayAppearsInThrows()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 14, Name = "Shot Put Relay", EventType = EventType.ThrowsRelay, EventCategory = EventCategory.Relays, SortOrder = 1 },
                    Performance = new Performance { DistanceInches = 480.0 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        result.Should().ContainKey(EventCategory.Throws);
        result.Should().NotContainKey(EventCategory.Relays);
    }

    [Fact]
    public async Task GetActiveAthletesGroupedByEventCategoryAsync_RelayAndIndividualEventsMergeIntoSameCategory()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2025 };
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = athlete,
                    Event = new Event { Id = 1, Name = "100m", EventType = EventType.Running, EventCategory = EventCategory.Sprints, SortOrder = 1 },
                    Performance = new Performance { TimeSeconds = 12.1 }
                },
                new()
                {
                    Athlete = athlete,
                    Event = new Event { Id = 10, Name = "4x100m Relay", EventType = EventType.RunningRelay, EventCategory = EventCategory.Relays, SortOrder = 10 },
                    Performance = new Performance { TimeSeconds = 51.5 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetActiveAthletesGroupedByEventCategoryAsync(2024);

        // Athlete appears exactly once in Sprints with both events listed
        result.Should().ContainKey(EventCategory.Sprints);
        result[EventCategory.Sprints].Should().ContainSingle(a => a.FullName == "Jane Doe");
        result[EventCategory.Sprints].First().EventsInCategory.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetFormerAthletesGroupedByGraduationYearAsync_OnlyReturnsInactiveAthletes()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete
                        { Id = 1, FirstName = "Zoe", LastName = "Williams", IsActive = false, GraduationYear = 2022 },
                    Event = new Event { Id = 3, Name = "800m", EventCategory = EventCategory.Distance },
                    Performance = new Performance { TimeSeconds = 132.5 }
                },
                new()
                {
                    Athlete = new Athlete
                        { Id = 2, FirstName = "Mike", LastName = "Thomas", IsActive = true, GraduationYear = 2025 },
                    Event = new Event { Id = 4, Name = "High Jump", EventCategory = EventCategory.Jumps },
                    Performance = new Performance { DistanceInches = 72 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetFormerAthletesGroupedByGraduationYearAsync(2024);

        result.Should().ContainKey(2022);
        result[2022].Should().OnlyContain(a => a.FullName == "Zoe Williams");
    }

    [Fact]
    public async Task GetFormerAthletesGroupedByGraduationYearAsync_ComputesBestTimePR()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete
                        { Id = 3, FirstName = "Liam", LastName = "Brown", IsActive = false, GraduationYear = 2021 },
                    Event = new Event { Id = 5, Name = "1600m", EventCategory = EventCategory.Distance },
                    Performance = new Performance { TimeSeconds = 300.22 }
                },
                new()
                {
                    Athlete = new Athlete
                        { Id = 3, FirstName = "Liam", LastName = "Brown", IsActive = false, GraduationYear = 2021 },
                    Event = new Event { Id = 5, Name = "1600m", EventCategory = EventCategory.Distance },
                    Performance = new Performance { TimeSeconds = 298.75 }
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetFormerAthletesGroupedByGraduationYearAsync(2024);

        var pr = result[2021].First().EventsInCategory.First().PersonalRecord;
        pr.Should().Be("4:58.75");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullIfNotFound()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Athlete?)null);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetByIdAsync(999);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_ReturnsNewId()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var vm = new AthleteViewModel { FirstName = "X", LastName = "Y", GraduationYear = 2025 };
        mockRepo.Setup(r => r.CreateAsync(It.IsAny<Athlete>())).ReturnsAsync(42);

        var service = new AthleteService(mockRepo.Object);
        var id = await service.CreateAsync(vm);

        id.Should().Be(42);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsTrue()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var vm = new AthleteViewModel { Id = 1, FirstName = "Edit", LastName = "User", GraduationYear = 2024 };
        mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Athlete>())).ReturnsAsync(true);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.UpdateAsync(vm);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenNotFound()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Athlete?)null);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.DeleteAsync(1);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_ReturnsTrue_WhenDeleted()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var entity = new Athlete { Id = 1, FirstName = "A", LastName = "B", GraduationYear = 2024 };
        mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(entity);
        mockRepo.Setup(r => r.DeleteAsync(entity)).ReturnsAsync(true);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.DeleteAsync(1);

        result.Should().BeTrue();
    }

    // -------------------------------------------------------------------------
    // GetAthleteDetailsAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetAthleteDetailsAsync_ReturnsNull_WhenAthleteNotFound()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((Athlete?)null);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("unknown-athlete", 2024);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_ReturnsBasicInfo_WhenNoPerformances()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(new List<AthletePerformanceDto>());

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result.Should().NotBeNull();
        result!.FirstName.Should().Be("Jane");
        result.LastName.Should().Be("Doe");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_IndividualPRs_UsePersonalBestFlag()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { EventId = 1, EventName = "100m", TimeSeconds = 11.5, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Slower mark — PersonalBest = false — should NOT appear in PR table
            new() { EventId = 1, EventName = "100m", TimeSeconds = 12.0, PersonalBest = false,
                    MeetName = "Winter Meet", MeetDate = new DateTime(2024, 1, 15),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.PersonalRecords.Should().HaveCount(1);
        result.PersonalRecords.First().Performance.Should().Be("11.50");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_NoMarkResults_AppearInSeasonLists_ButNeverInPRsOrCounts()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "Discus", EventType = EventType.Field, DistanceInches = 900, PersonalBest = true, PRAtTime = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
        };
        var noMarks = new List<AthletePerformanceDto>
        {
            // same event: fouled out at a later meet
            new() { PerformanceId = 2, EventId = 1, EventName = "Discus", EventType = EventType.Field, ResultStatus = ResultStatus.NoMark,
                    MeetName = "MAC", MeetDate = new DateTime(2024, 5, 9),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
            // an event she never recorded a mark in
            new() { PerformanceId = 3, EventId = 2, EventName = "100m", EventType = EventType.Running, ResultStatus = ResultStatus.Disqualified,
                    MeetName = "MAC", MeetDate = new DateTime(2024, 5, 9),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);
        mockRepo.Setup(r => r.GetNoMarkResultsForAthleteAsync(1)).ReturnsAsync(noMarks);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.PersonalRecords.Should().HaveCount(1);
        result.PersonalRecords.Single().Performance.Should().Be("75-00.00");
        var season = result.Seasons.Single();
        season.PRCount.Should().Be(1);
        var discus = season.EventGroups.Single(g => g.EventName == "Discus");
        discus.IsFieldEvent.Should().BeTrue();
        discus.PersonalRecordPerformance.Should().Be("75-00.00", "the season best ignores the no-mark row");
        discus.Performances.Select(p => p.Performance).Should().Contain(new[] { "75-00.00", "NM" });
        discus.Performances.Single(p => p.ResultStatus == ResultStatus.NoMark).RawValue.Should().BeNull();
        var dash = season.EventGroups.Single(g => g.EventName == "100m");
        dash.IsFieldEvent.Should().BeFalse();
        dash.PersonalRecordPerformance.Should().BeEmpty();
        dash.Performances.Single().Performance.Should().Be("DQ");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_RelayPRs_UseBestPerEvent_NotPersonalBestFlag()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Best relay time — PersonalBest = false (unreliable flag) — MUST still appear
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0, PersonalBest = false,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
            // Slower relay — PersonalBest = false
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 210.0, PersonalBest = false,
                    MeetName = "Winter Meet", MeetDate = new DateTime(2024, 1, 15),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var relayPR = result!.PersonalRecords.FirstOrDefault(pr => pr.IsRelay);
        relayPR.Should().NotBeNull("relay PR should appear even when PersonalBest flag is false");
        relayPR!.Performance.Should().Be("3:20.00"); // 200 seconds
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_TopSprintEvent_PicksHighestPercentile_WhenNoAllTimeRank()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Sorts first structurally (lower EventSortOrder) but a mediocre percentile
            new() { EventId = 1, EventName = "100m", TimeSeconds = 13.5, PersonalBest = true,
                    EventCategorySortOrder = 10, EventSortOrder = 1, Percentile = 40, AllTimeRank = null,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Sorts second structurally but is genuinely the athlete's best event
            new() { EventId = 2, EventName = "400m", TimeSeconds = 58.0, PersonalBest = true,
                    EventCategorySortOrder = 10, EventSortOrder = 2, Percentile = 92, AllTimeRank = null,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.TopSprintEvent.Should().NotBeNull();
        result.TopSprintEvent!.EventName.Should().Be("400m", "the 400m has the higher percentile even though the 100m sorts first structurally");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_TopSprintEvent_PrefersAllTimeRank_OverPercentile()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Lower percentile but an actual all-time top-10 rank — should still win
            new() { EventId = 1, EventName = "100m", TimeSeconds = 12.0, PersonalBest = true,
                    EventCategorySortOrder = 10, EventSortOrder = 1, Percentile = 60, AllTimeRank = 8,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Higher percentile but no all-time rank at all
            new() { EventId = 2, EventName = "400m", TimeSeconds = 58.0, PersonalBest = true,
                    EventCategorySortOrder = 10, EventSortOrder = 2, Percentile = 95, AllTimeRank = null,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.TopSprintEvent!.EventName.Should().Be("100m", "an actual all-time top-10 rank should outrank a merely-higher percentile");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_SupersededPR_KeepsItsCredit_ButPRTableUsesCurrentBest()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // debut, later beaten: PRAtTime stays set though PersonalBest was cleared by the later mark
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", EventType = EventType.Running, TimeSeconds = 12.5, PRAtTime = true, PreviousBest = null,
                    SRAtTime = false, MeetName = "Opener", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
            // improved on 12.5, itself beaten later
            new() { PerformanceId = 2, EventId = 1, EventName = "100m", EventType = EventType.Running, TimeSeconds = 12.0, PRAtTime = true, PreviousBest = 12.5,
                    MeetName = "Mid", MeetDate = new DateTime(2024, 4, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
            // current best; broke the school record when set, since passed
            new() { PerformanceId = 3, EventId = 1, EventName = "100m", EventType = EventType.Running, TimeSeconds = 11.5, PersonalBest = true, PRAtTime = true, PreviousBest = 12.0,
                    SRAtTime = true, BrokeRecord = true, AllTimeRank = 4, MeetName = "Finale", MeetDate = new DateTime(2024, 5, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
            // slower than the best, not a PR
            new() { PerformanceId = 4, EventId = 1, EventName = "100m", EventType = EventType.Running, TimeSeconds = 11.8,
                    MeetName = "After", MeetDate = new DateTime(2024, 5, 8),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1), Environment = Environment.Outdoor },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var result = await new AthleteService(mockRepo.Object).GetAthleteDetailsAsync("jane-doe", 2024);

        result!.TotalPRs.Should().Be(3, "every mark that beat an earlier one counts, not just the surviving best");
        var season = result.Seasons.Single();
        season.PRCount.Should().Be(3);
        season.SchoolRecordCount.Should().Be(1);
        result.PersonalRecords.Single().Performance.Should().Be("11.50");
        var rows = season.EventGroups.Single().Performances.OrderBy(p => p.Date).ToList();
        rows.Select(p => p.IsPersonalBest).Should().Equal(true, true, true, false);
        rows.Select(p => p.IsCurrentPersonalBest).Should().Equal(false, false, true, false);
        rows.Select(p => p.PreviousBest).Should().Equal(null, "12.50", "12.00", null);
        rows[2].WasSchoolRecord.Should().BeTrue();
        rows[2].IsSchoolRecord.Should().BeFalse();
    }

    [Fact]
    public async Task ATiedIndoorBest_BelongsToTheFirstMeet_AndTheHeroSaysIndoor()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        AthletePerformanceDto Mark(int id, int month, bool pr, int? rank) => new()
        {
            PerformanceId = id, EventId = 1, EventName = "800M", EventType = EventType.Running, TimeSeconds = 129.27, PersonalBest = true, PRAtTime = pr,
            AllTimeRank = rank, MeetName = $"Meet {id}", MeetDate = new DateTime(2023, month, 1), SeasonName = "2022-2023", SeasonStartDate = new DateTime(2022, 12, 1), Environment = Environment.Indoor
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female });
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync([Mark(2, 2, false, 3), Mark(1, 1, true, null)]);

        var result = await new AthleteService(mockRepo.Object).GetAthleteDetailsAsync("jane-doe", 2024);

        result!.PersonalRecords.Single().Should().Match<PersonalRecordViewModel>(r => r.MeetName == "Meet 1" && r.AllTimeRank == 3);
        result.Seasons.Single().EventGroups.Single().Performances.Single(p => p.AllTimeRank != null).MeetName.Should().Be("Meet 1");
        result.TopSprintEvent!.Label.Should().Be("Indoor 800M");
    }

    [Fact]
    public async Task RosterLists_MoveAGraduateStillFlaggedActive_ToFormer()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        AthleteEventParticipation Entry(int id, int year, bool active) => new()
        {
            Athlete = new Athlete { Id = id, FirstName = "A", LastName = $"No{id}", IsActive = active, GraduationYear = year },
            Event = new Event { Id = 1, Name = "100M", EventType = EventType.Running, EventCategory = EventCategory.Sprints },
            Performance = new Performance { TimeSeconds = 12 }
        };
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync()).ReturnsAsync([Entry(1, 2026, true), Entry(2, 2027, true), Entry(3, 2028, false)]);
        var service = new AthleteService(mockRepo.Object);

        (await service.GetActiveAthletesGroupedByEventCategoryAsync(2027))[EventCategory.Sprints].Select(a => (a.LastName, a.Class)).Should().Equal(("No2", "Senior"));
        (await service.GetFormerAthletesGroupedByGraduationYearAsync(2027)).Keys.Should().BeEquivalentTo([2026, 2028]);
        (await service.GetActiveAthletesGroupedByEventCategoryAsync(2026))[EventCategory.Sprints].Should().HaveCount(2, "a senior stays on the team until the school year ends");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_ABestMatchedLater_ShowsTheMarkThatHoldsTheRecord()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        AthletePerformanceDto Vault(string date, int? rank) => new()
        {
            EventId = 1, EventName = "Pole Vault", DistanceInches = 177, PersonalBest = true, AllTimeRank = rank, MeetName = date, MeetDate = DateTime.Parse(date),
            SeasonName = "2023-2024", SeasonStartDate = new DateTime(2023, 8, 1), Environment = Environment.Indoor
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2024, Gender = Gender.Female });
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync([Vault("2024-02-17", 1), Vault("2024-03-01", null)]);

        var result = await new AthleteService(mockRepo.Object).GetAthleteDetailsAsync("jane-doe", 2024);

        var best = result!.PersonalRecords.Single();
        best.IsSchoolRecord.Should().BeTrue();
        best.MeetName.Should().Be("2024-02-17");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_TotalPRs_CountsOnlyIndividualPerformances()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { EventId = 1, EventName = "100m", TimeSeconds = 11.5, PersonalBest = true, PRAtTime = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Relay with PersonalBest = true — must NOT count toward TotalPRs
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.TotalPRs.Should().Be(1); // only the individual 100m
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_TotalSchoolRecords_CountsAllEventsWhereAllTimeRankIsOne()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Individual school record — AllTimeRank = 1 (SchoolRecord flag not relied upon)
            new() { EventId = 1, EventName = "100m", TimeSeconds = 11.5, PersonalBest = true,
                    SchoolRecord = true, AllTimeRank = 1,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Relay school record — SchoolRecord flag = false (unreliable) but AllTimeRank = 1
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0, PersonalBest = false,
                    SchoolRecord = false, AllTimeRank = 1,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.TotalSchoolRecords.Should().Be(2); // 1 individual + 1 relay, both AllTimeRank = 1
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_RelayIsSchoolRecord_WhenAllTimeRankIsOne()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0, PersonalBest = false,
                    SchoolRecord = false, AllTimeRank = 1,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var relayPR = result!.PersonalRecords.First(pr => pr.IsRelay);
        relayPR.IsSchoolRecord.Should().BeTrue();
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_Seasons_OrderedMostRecentFirst()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { EventId = 1, EventName = "100m", TimeSeconds = 11.5, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2023, 3, 1),
                    SeasonName = "2022-2023", SeasonStartDate = new DateTime(2023, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { EventId = 1, EventName = "100m", TimeSeconds = 11.2, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.Seasons.Should().HaveCount(2);
        result.Seasons[0].SeasonName.Should().Be("2023-2024"); // most recent first
        result.Seasons[1].SeasonName.Should().Be("2022-2023");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_RelayMembers_ParsedFromPipeSeparatedString()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0, PersonalBest = false,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor,
                    RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var relayPR = result!.PersonalRecords.First(pr => pr.IsRelay);
        relayPR.RelayMembers.Should().HaveCount(4);
        relayPR.RelayMembers.Should().Contain("Jane Doe");
        relayPR.RelayMembers.Should().Contain("Sarah Brown");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_SeasonPerformance_HasAttemptSeries_WhenAttemptsRecorded()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var mockAttemptRepo = new Mock<IPerformanceAttemptRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 42, EventId = 5, EventName = "Shot Put", DistanceInches = 480, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);
        mockAttemptRepo.Setup(r => r.GetAttemptsForPerformancesAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<PerformanceAttempt>
            {
                new() { PerformanceId = 42, AttemptNumber = 1, DistanceInches = 460 },
                new() { PerformanceId = 42, AttemptNumber = 2, IsFoul = true },
                new() { PerformanceId = 42, AttemptNumber = 3, DistanceInches = 480 },
            });

        var service = new AthleteService(mockRepo.Object, mockAttemptRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var seasonPerf = result!.Seasons.Single().EventGroups.Single().Performances.Single();
        seasonPerf.AttemptSeries.HasAttempts.Should().BeTrue();
        seasonPerf.AttemptSeries.Attempts.Should().HaveCount(3);
        seasonPerf.AttemptSeries.Attempts.Single(a => a.IsBest).DistanceInches.Should().Be(480);
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_SeasonPerformance_HasNoAttemptSeries_WhenNoneRecorded()
    {
        // Silent-by-default: a performance with no PerformanceAttempts rows must render
        // identically to today — AttemptSeries.HasAttempts must be false, not just empty-ish.
        var mockRepo = new Mock<IAthleteRepository>();
        var mockAttemptRepo = new Mock<IPerformanceAttemptRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 99, EventId = 5, EventName = "Shot Put", DistanceInches = 480, PersonalBest = true,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);
        mockAttemptRepo.Setup(r => r.GetAttemptsForPerformancesAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<PerformanceAttempt>());

        var service = new AthleteService(mockRepo.Object, mockAttemptRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var seasonPerf = result!.Seasons.Single().EventGroups.Single().Performances.Single();
        seasonPerf.AttemptSeries.HasAttempts.Should().BeFalse();
    }

    // -------------------------------------------------------------------------
    // Career progression charts (issue #26)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_RecordZoneSuppressed_WhenAthleteHoldsRecord()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 11.5, AllTimeRank = 1,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);
        mockRepo.Setup(r => r.GetSchoolRecordsForEventsAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<EventRecordDto> { new() { EventId = 1, TimeSeconds = 11.5 } });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.CareerCharts.Single().ShowRecordZone.Should().BeFalse("the athlete already holds this record — the zone would be empty");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_RecordZoneShown_WhenAthleteDoesNotHoldRecord()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 12.5, AllTimeRank = 15,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);
        mockRepo.Setup(r => r.GetSchoolRecordsForEventsAsync(It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new List<EventRecordDto> { new() { EventId = 1, TimeSeconds = 11.0 } });

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var chart = result!.CareerCharts.Single();
        chart.ShowRecordZone.Should().BeTrue();
        chart.RecordLinePixelY.Should().NotBeNull();
        // Record zone must span from the top of the plot down to the record line.
        chart.RecordZoneTopPixelY.Should().Be(chart.PlotTop);
        chart.RecordZoneBottomPixelY.Should().Be(chart.RecordLinePixelY);
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_MedianBandSuppressed_ForRelayEvents()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 10, EventName = "4x400m Relay", TimeSeconds = 200.0,
                    EventMarkCount = 50, MedianValue = 210.0, Q1Value = 205.0, Q3Value = 215.0,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = "Jane Doe|~|Mary Smith|~|Lisa Jones|~|Sarah Brown" },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.CareerCharts.Single().ShowMedianBand.Should().BeFalse("relay event populations are unstable — the median band must be suppressed regardless of mark count");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_MedianBandSuppressed_WhenFewerThanTenMarks()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 12.5,
                    EventMarkCount = 8, MedianValue = null, Q1Value = null, Q3Value = null,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.CareerCharts.Single().ShowMedianBand.Should().BeFalse("EventStatistics leaves Median/Q1/Q3 null below the 10-mark floor");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_MedianBandShown_WhenIndividualEventWithTenOrMoreMarks()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 12.5,
                    EventMarkCount = 50, MedianValue = 12.8, Q1Value = 12.6, Q3Value = 13.0,
                    MeetName = "Spring Meet", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var chart = result!.CareerCharts.Single();
        chart.ShowMedianBand.Should().BeTrue();
        chart.IqrZoneTopPixelY.Should().NotBeNull();
        chart.IqrZoneBottomPixelY.Should().NotBeNull();
        chart.IqrZoneTopPixelY!.Value.Should().BeLessThanOrEqualTo(chart.IqrZoneBottomPixelY!.Value, "top/bottom must already be pixel-ordered regardless of event type — the view should never need to reason about which is smaller");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_FlagsCorrectPointAsCareerBest()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 13.0,
                    MeetName = "Meet 1", MeetDate = new DateTime(2023, 3, 1),
                    SeasonName = "2022-2023", SeasonStartDate = new DateTime(2023, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 2, EventId = 1, EventName = "100m", TimeSeconds = 11.8,
                    MeetName = "Meet 2", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 3, EventId = 1, EventName = "100m", TimeSeconds = 12.4,
                    MeetName = "Meet 3", MeetDate = new DateTime(2025, 3, 1),
                    SeasonName = "2024-2025", SeasonStartDate = new DateTime(2025, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var chart = result!.CareerCharts.Single();
        chart.Points.Should().HaveCount(3);
        chart.Points.Single(p => p.IsCareerBest).Formatted.Should().Be("11.80");
        chart.CareerBestFormatted.Should().Be("11.80");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_OneChartPerDistinctEvent()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 12.5,
                    MeetName = "Meet 1", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 2, EventId = 2, EventName = "200m", TimeSeconds = 26.0,
                    MeetName = "Meet 1", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        result!.CareerCharts.Should().HaveCount(2);
        result.CareerCharts.Select(c => c.EventId).Should().BeEquivalentTo(new[] { 1, 2 });
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_ClassTickLabels_UseJrAndSr_NotJuAndSe()
    {
        // Regression test: a raw [..2] substring on "Junior"/"Senior" produces "Ju"/"Se",
        // not the intended "Jr"/"Sr" — caught from a real production screenshot.
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2024, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Jan 2023, graduationYear 2024 → Junior year
            new() { PerformanceId = 1, EventId = 1, EventName = "Shot Put", DistanceInches = 400,
                    MeetName = "Meet 1", MeetDate = new DateTime(2023, 1, 15),
                    SeasonName = "2022-2023", SeasonStartDate = new DateTime(2023, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Jan 2024, graduationYear 2024 → Senior year
            new() { PerformanceId = 2, EventId = 1, EventName = "Shot Put", DistanceInches = 420,
                    MeetName = "Meet 2", MeetDate = new DateTime(2024, 1, 15),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var labels = result!.CareerCharts.Single().ClassTicks.Select(t => t.Label).ToList();
        labels.Should().Contain("Jr").And.Contain("Sr");
        labels.Should().NotContain("Ju").And.NotContain("Se");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_PointsAreEvenlySpaced_NotClusteredByCalendarDate()
    {
        // Regression test: date-proportional X spacing crushed all meaningful points into a
        // few dense clusters separated by months-long off-season gaps — confirmed against a
        // real chart screenshot. Spacing must be by chronological ORDER, not by date delta.
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            new() { PerformanceId = 1, EventId = 1, EventName = "100m", TimeSeconds = 13.0,
                    MeetName = "Meet 1", MeetDate = new DateTime(2023, 3, 1), // day 0
                    SeasonName = "2022-2023", SeasonStartDate = new DateTime(2023, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 2, EventId = 1, EventName = "100m", TimeSeconds = 12.8,
                    MeetName = "Meet 2", MeetDate = new DateTime(2023, 3, 3), // 2 days later — dense cluster
                    SeasonName = "2022-2023", SeasonStartDate = new DateTime(2023, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 3, EventId = 1, EventName = "100m", TimeSeconds = 12.4,
                    MeetName = "Meet 3", MeetDate = new DateTime(2024, 5, 1), // ~14 months later — long off-season gap
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var xs = result!.CareerCharts.Single().Points.Select(p => p.PixelX).ToList();
        var gap1 = xs[1] - xs[0];
        var gap2 = xs[2] - xs[1];
        gap1.Should().BeApproximately(gap2, 0.01, "spacing must be uniform by chronological order regardless of the wildly uneven real date gaps between these three performances");
    }

    [Fact]
    public async Task GetAthleteDetailsAsync_CareerChart_IndoorAndOutdoorSameEventName_AreSeparateChartsWithEnvironmentSet()
    {
        // Regression test: Indoor/Outdoor versions of the same event name (e.g. "Shot Put") are
        // different EventIds and correctly become separate charts — but a real screenshot showed
        // both tabs just said "Shot Put" with nothing to tell them apart. Environment must be set
        // per chart, and same-named charts must sort adjacent (Outdoor first) instead of scattered.
        var mockRepo = new Mock<IAthleteRepository>();
        var athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female };
        var performances = new List<AthletePerformanceDto>
        {
            // Outdoor Shot Put — 3 marks (EventId 1)
            new() { PerformanceId = 1, EventId = 1, EventName = "Shot Put", DistanceInches = 400,
                    MeetName = "Meet 1", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 2, EventId = 1, EventName = "Shot Put", DistanceInches = 410,
                    MeetName = "Meet 2", MeetDate = new DateTime(2024, 4, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            new() { PerformanceId = 3, EventId = 1, EventName = "Shot Put", DistanceInches = 420,
                    MeetName = "Meet 3", MeetDate = new DateTime(2024, 5, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
            // Indoor Shot Put — 1 mark (EventId 2, different from EventId 1 despite the same name)
            new() { PerformanceId = 4, EventId = 2, EventName = "Shot Put", DistanceInches = 395,
                    MeetName = "Meet 4", MeetDate = new DateTime(2024, 1, 15),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Indoor, RelayAthletes = null },
            // Unrelated event in between, to prove grouping isn't accidental adjacency from insertion order
            new() { PerformanceId = 5, EventId = 3, EventName = "Discus", DistanceInches = 300,
                    MeetName = "Meet 5", MeetDate = new DateTime(2024, 3, 1),
                    SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor, RelayAthletes = null },
        };
        mockRepo.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe")).ReturnsAsync(athlete);
        mockRepo.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(performances);

        var service = new AthleteService(mockRepo.Object);
        var result = await service.GetAthleteDetailsAsync("jane-doe", 2024);

        var shotPutCharts = result!.CareerCharts.Where(c => c.EventName == "Shot Put").ToList();
        shotPutCharts.Should().HaveCount(2);
        shotPutCharts.Select(c => c.Environment).Should().BeEquivalentTo(new[] { Environment.Outdoor, Environment.Indoor });

        // The two Shot Put charts (higher total point count than Discus) must sort adjacent,
        // Outdoor first, not scattered wherever raw per-chart point count happened to land them.
        var names = result.CareerCharts.Select(c => c.EventName).ToList();
        var firstShotPutIndex = names.IndexOf("Shot Put");
        names[firstShotPutIndex + 1].Should().Be("Shot Put");
        result.CareerCharts[firstShotPutIndex].Environment.Should().Be(Environment.Outdoor);
        result.CareerCharts[firstShotPutIndex + 1].Environment.Should().Be(Environment.Indoor);
    }

    [Fact]
    public async Task FormerAthletes_TopEvent_PicksHighestPercentileEvent_NotFirstBySortOrder()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = false, GraduationYear = 2025 },
                    Event = new Event { Id = 1, Name = "100m", EventType = EventType.Running, SortOrder = 1 },
                    Performance = new Performance { TimeSeconds = 12.5, Percentile = 40 },
                    SeasonStartDate = new DateTime(2024, 3, 1), SeasonName = "2023-2024"
                },
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = false, GraduationYear = 2025 },
                    Event = new Event { Id = 2, Name = "Shot Put", EventType = EventType.Field, EventCategory = EventCategory.Throws, SortOrder = 2 },
                    Performance = new Performance { DistanceInches = 400, Percentile = 92 },
                    SeasonStartDate = new DateTime(2024, 3, 1), SeasonName = "2023-2024"
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = (await service.GetFormerAthletesGroupedByGraduationYearAsync(2024))[2025];

        result.Should().HaveCount(1);
        result[0].TopEvent.Should().NotBeNull();
        result[0].TopEvent!.Name.Should().Be("Shot Put");
        result[0].TopEvent!.Percentile.Should().Be(92);
    }

    [Fact]
    public async Task FormerAthletes_TopEvent_FallsBackToFirstBySortOrder_WhenNoPercentileData()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync())
            .ReturnsAsync(new List<AthleteEventParticipation>
            {
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = false, GraduationYear = 2025 },
                    Event = new Event { Id = 1, Name = "100m", EventType = EventType.Running, SortOrder = 1 },
                    Performance = new Performance { TimeSeconds = 12.5, Percentile = null },
                    SeasonStartDate = new DateTime(2024, 3, 1), SeasonName = "2023-2024"
                },
                new()
                {
                    Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = false, GraduationYear = 2025 },
                    Event = new Event { Id = 2, Name = "Shot Put", EventType = EventType.Field, EventCategory = EventCategory.Throws, SortOrder = 2 },
                    Performance = new Performance { DistanceInches = 400, Percentile = null },
                    SeasonStartDate = new DateTime(2024, 3, 1), SeasonName = "2023-2024"
                }
            });

        var service = new AthleteService(mockRepo.Object);
        var result = (await service.GetFormerAthletesGroupedByGraduationYearAsync(2024))[2025];

        result[0].TopEvent!.Name.Should().Be("100m");
    }

    private static AthleteEventParticipation Perf(bool active, int eventId, string name, EventType type, EventCategory cat, Environment env, int sort, byte? pct, double? time = null, double? dist = null) => new()
    {
        Athlete = new Athlete { Id = 1, FirstName = "Caleb", LastName = "Runner", IsActive = active, GraduationYear = 2026 },
        Event = new Event { Id = eventId, Name = name, EventType = type, EventCategory = cat, Environment = env, SortOrder = sort },
        Performance = new Performance { TimeSeconds = time ?? (dist == null ? 100 : null), DistanceInches = dist, Percentile = pct },
        SeasonStartDate = new DateTime(2025, 8, 1), SeasonName = "2025-2026"
    };

    [Fact]
    public async Task FormerAthletes_TopEvent_IsBestIndividualEvent_NotAFirstSortedRelay()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync()).ReturnsAsync(new List<AthleteEventParticipation>
        {
            Perf(false, 1, "4x200M Relay", EventType.RunningRelay, EventCategory.Relays, Environment.Indoor, 1, 100),
            Perf(false, 2, "1600M", EventType.Running, EventCategory.Distance, Environment.Outdoor, 5, 99),
            Perf(false, 3, "3200M", EventType.Running, EventCategory.Distance, Environment.Outdoor, 6, 100),
        });

        var top = (await new AthleteService(mockRepo.Object).GetFormerAthletesGroupedByGraduationYearAsync(2024))[2026].Single().TopEvent;

        top!.Name.Should().Be("3200M");
    }

    [Fact]
    public async Task FormerAthletes_TopEvent_RelayOnlyAthleteHasNoTopEvent()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync()).ReturnsAsync(new List<AthleteEventParticipation>
        {
            Perf(false, 1, "4x100M Relay", EventType.RunningRelay, EventCategory.Relays, Environment.Outdoor, 1, 60),
            Perf(false, 2, "4x400M Relay", EventType.RunningRelay, EventCategory.Relays, Environment.Outdoor, 2, 80),
        });

        var top = (await new AthleteService(mockRepo.Object).GetFormerAthletesGroupedByGraduationYearAsync(2024))[2026].Single().TopEvent;

        top.Should().BeNull();
    }

    [Fact]
    public async Task FormerAthletes_TopEvent_PercentileTieGoesToOutdoorAndIndoorIsLabelled()
    {
        var mockRepo = new Mock<IAthleteRepository>();
        mockRepo.Setup(r => r.GetAllWithPerformancesAsync()).ReturnsAsync(new List<AthleteEventParticipation>
        {
            Perf(false, 1, "1600M", EventType.Running, EventCategory.Distance, Environment.Indoor, 1, 95),
            Perf(false, 2, "1600M", EventType.Running, EventCategory.Distance, Environment.Outdoor, 2, 95),
        });

        var top = (await new AthleteService(mockRepo.Object).GetFormerAthletesGroupedByGraduationYearAsync(2024))[2026].Single().TopEvent;

        top!.Environment.Should().Be(Environment.Outdoor);
        top.DisplayName.Should().Be("1600M");
        new EventParticipationViewModel { Name = "1600M", Environment = Environment.Indoor }.DisplayName.Should().Be("1600M (indoor)");
    }
}
