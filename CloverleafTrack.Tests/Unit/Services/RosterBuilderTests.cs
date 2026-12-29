using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Models.Helpers;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels;
using FluentAssertions;
using Moq;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class RosterBuilderTests
{
    private static readonly Dictionary<int, List<AthleteViewModel>> NoFormer = new();

    private static EventParticipationViewModel Ev(string name, int sort = 0, bool relay = false, Environment env = Environment.Outdoor) =>
        new() { Name = name, SortOrder = sort, IsRelay = relay, Environment = env };

    private static AthleteViewModel Person(int id, string first, string last, params EventParticipationViewModel[] events) =>
        new() { Id = id, FirstName = first, LastName = last, Class = "Junior", EventsInCategory = events.ToList() };

    private static List<string> EventsFor(params EventParticipationViewModel[] events) =>
        RosterBuilder.Build(new Dictionary<EventCategory, List<AthleteViewModel>>
        {
            [EventCategory.Sprints] = [Person(1, "Jane", "Doe", events)]
        }, NoFormer).Groups.Single().Athletes.Single().Events;

    // Every running relay on file, in the group the approved roster puts it in.
    [Theory]
    [InlineData("4x100M Relay", EventCategory.Sprints)]
    [InlineData("4x200M Relay", EventCategory.Sprints)]
    [InlineData("4x400M Relay", EventCategory.Sprints)]
    [InlineData("Mixed 4x400M Relay", EventCategory.Sprints)]
    [InlineData("Swedish Relay", EventCategory.Sprints)]
    [InlineData("800M Sprint Medley", EventCategory.Sprints)]
    [InlineData("1600M Intermediate Medley", EventCategory.Sprints)]
    [InlineData("2400M Intermediate Medley", EventCategory.Distance)]
    [InlineData("4K Distance Medley", EventCategory.Distance)]
    [InlineData("4x800M Relay", EventCategory.Distance)]
    [InlineData("Mixed 4x800M Relay", EventCategory.Distance)]
    [InlineData("4x1600M Relay", EventCategory.Distance)]
    [InlineData("4x440 Yard Relay", EventCategory.Sprints)]
    [InlineData("880 Yard Medley Relay", EventCategory.Sprints)]
    [InlineData("4x880 Yard Relay", EventCategory.Distance)]
    [InlineData("4x400M Steeple Relay", EventCategory.Distance)]
    [InlineData("4x100M Shuttle Hurdles", EventCategory.Hurdles)]
    [InlineData("4x300M Shuttle Hurdles", EventCategory.Hurdles)]
    [InlineData("4x100M Weight Relay", EventCategory.Throws)]
    public async Task RunningRelay_GoesToTheGroupOfThePeopleWhoRunIt(string relay, EventCategory expected)
    {
        var repo = new Mock<IAthleteRepository>();
        repo.Setup(r => r.GetAllWithPerformancesAsync()).ReturnsAsync(
        [
            new AthleteEventParticipation
            {
                Athlete = new Athlete { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, GraduationYear = 2026 },
                Event = new Event { Id = 1, Name = relay, EventType = EventType.RunningRelay, EventCategory = EventCategory.Relays },
                Performance = new Performance { TimeSeconds = 100 }
            }
        ]);

        var result = await new AthleteService(repo.Object).GetActiveAthletesGroupedByEventCategoryAsync(2026);

        result.Keys.Should().Equal(expected);
        result[expected].Single().EventsInCategory.Single().IsRelay.Should().BeTrue();
    }

    [Fact]
    public void Events_IndoorAndOutdoorAreListedOnce_ShortestFirst_RelaysLast()
    {
        EventsFor(
                Ev("4x400M Relay", 1, relay: true), Ev("800M Sprint Medley", 2, relay: true), Ev("4x100M Relay", 3, relay: true),
                Ev("200M", 20), Ev("200M", 20, env: Environment.Indoor), Ev("100M", 10), Ev("60M", 10, env: Environment.Indoor))
            .Should().Equal("60M", "100M", "200M", "4x100M", "4x400M", "800M sprint medley");
    }

    [Fact]
    public void Events_FieldEventsKeepSiteOrder_AndReadAsOneSentence()
    {
        EventsFor(
                Ev("3-Person Shot Put Relay", 1, relay: true), Ev("3-Person Discus Relay", 2, relay: true), Ev("4x100M Weight Relay", 3, relay: true),
                Ev("Discus", 340), Ev("Shot Put", 300))
            .Should().Equal("Shot put", "discus", "4x100M weight relay", "3-person discus", "3-person shot put");
    }

    [Theory]
    [InlineData("4x400M Relay", "4x400M")]
    [InlineData("4x440 Yard Relay", "4x440 yard")]
    [InlineData("Mixed 4x400M Relay", "Mixed 4x400M")]
    [InlineData("Swedish Relay", "Swedish relay")]
    [InlineData("4K Distance Medley", "4K distance medley")]
    [InlineData("2-Person Pole Vault Relay", "2-person pole vault")]
    [InlineData("300M Hurdles", "300M hurdles")]
    public void ShortName(string name, string expected) => EventsFor(Ev(name)).Should().Equal(expected);

    [Fact]
    public void Groups_FollowDisplayOrder_PeopleByLastName_AndCountEachPersonOnce()
    {
        var adam = Person(1, "Adam", "Gray", Ev("Discus"));
        var shae = Person(2, "Shae", "Allis", Ev("100M"));
        var vm = RosterBuilder.Build(new Dictionary<EventCategory, List<AthleteViewModel>>
        {
            [EventCategory.Throws] = [adam],
            [EventCategory.Hurdles] = [shae],
            [EventCategory.Distance] = [shae],
            [EventCategory.Sprints] = [adam, shae]
        }, new Dictionary<int, List<AthleteViewModel>> { [2026] = [shae], [1962] = [adam, shae] });

        vm.Groups.Select(g => g.Name).Should().Equal("Sprints", "Distance", "Hurdles", "Throws");
        vm.Groups[0].Athletes.Select(a => a.FullName).Should().Equal("Shae Allis", "Adam Gray");
        vm.Groups[0].Athletes[0].ClassShort.Should().Be("Jr");
        vm.AthleteCount.Should().Be(2);
        vm.HasFreshmen.Should().BeFalse();
        vm.FormerAthleteCount.Should().Be(3);
        vm.EarliestFormerClass.Should().Be(1962);
    }

    [Fact]
    public void Former_NewestClassFirst_RelayOnlyAthleteIsStillListed()
    {
        var relayOnly = Person(1, "Pat", "Young");
        var thrower = Person(2, "Sam", "Ash");
        thrower.TopEvent = Ev("Shot Put");

        var vm = RosterBuilder.BuildFormer(new Dictionary<int, List<AthleteViewModel>> { [1996] = [thrower], [2026] = [relayOnly, thrower], [2028] = [thrower] }, currentSeason: 2027);

        vm.Classes.Select(c => c.Year).Should().Equal(2028, 2026, 1996);
        vm.DefaultClass.Should().Be(2026, "someone who left early must not decide which class the page opens on");
        vm.Classes[1].Athletes.Select(a => (a.FullName, a.MainEvent)).Should().Equal(("Sam Ash", "Shot put"), ("Pat Young", null));
        vm.AthleteCount.Should().Be(4);
    }
}
