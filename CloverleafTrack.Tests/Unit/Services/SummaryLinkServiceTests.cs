using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using FluentAssertions;
using Moq;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

/// <summary>The links in meet and athlete recaps on the admin review pages.</summary>
public class SummaryLinkServiceTests
{
    [Fact]
    public void Meet_recap_links_athletes_and_events()
    {
        var performances = new List<MeetPerformanceDto>
        {
            new()
            {
                PerformanceId = 1, EventId = 1, EventName = "100M", EventKey = "BOYS_OUTDOOR_100M", EventGender = Gender.Male,
                EventCategory = EventCategory.Sprints, EventType = EventType.Running, AthleteId = 5, AthleteName = "Grady Pamer", TimeSeconds = 11.9
            }
        };

        MeetSummaryLinkService.Linkify("Grady Pamer won the boys 100M.", performances, "x")
            .Should().Contain("href=\"/roster/grady-pamer\"").And.Contain("href=\"/events/boys_outdoor_100m\"").And.Contain("class=\"x\"");
    }

    [Fact]
    public async Task Athlete_recap_links_the_athlete_meets_and_events()
    {
        var athletes = new Mock<IAthleteRepository>();
        athletes.Setup(r => r.GetBySlugWithBasicInfoAsync("jane-doe"))
            .ReturnsAsync(new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", GraduationYear = 2025, Gender = Gender.Female });
        athletes.Setup(r => r.GetAllPerformancesForAthleteAsync(1)).ReturnsAsync(new List<AthletePerformanceDto>
        {
            new() { EventId = 7, EventName = "100M", TimeSeconds = 11.5, PersonalBest = true, MeetName = "2024 Spring Meet",
                    MeetDate = new DateTime(2024, 3, 1), SeasonName = "2023-2024", SeasonStartDate = new DateTime(2024, 1, 1),
                    Environment = Environment.Outdoor }
        });
        var events = new Mock<IAdminEventRepository>();
        events.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Event>
        {
            new() { Id = 7, Name = "100M", EventKey = "GIRLS_OUTDOOR_100M", Gender = Gender.Female, Environment = Environment.Outdoor }
        });
        var details = await new AthleteService(athletes.Object).GetAthleteDetailsAsync("jane-doe", 2025);

        (await new AthleteSummaryLinker(events.Object).LinkifyAsync(details!, "Jane Doe ran the 100M at the 2024 Spring Meet."))
            .Should().Contain("href=\"/roster/jane-doe\"").And.Contain("href=\"/events/girls_outdoor_100m\"").And.Contain("href=\"/meets/2024-spring-meet\"");
    }
}
