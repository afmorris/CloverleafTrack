using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Leaderboard;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class RecordsPageBuilderTests
{
    private static readonly List<Season> Seasons =
    [
        new() { Id = 1, StartDate = new DateTime(2024, 12, 1) },
        new() { Id = 2, StartDate = new DateTime(2025, 12, 1) },
        new() { Id = 3, StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2027, 6, 30), IsCurrentSeason = true }
    ];

    private static readonly DateTime InSeason = new(2027, 5, 2);

    private static LeaderboardDto Record(string name, EventCategory category, EventType type = EventType.Running, Gender gender = Gender.Male,
        Environment environment = Environment.Outdoor, int sort = 10, int? season = 1, int year = 2025, string? relay = null, double? inches = null) => new()
    {
        EventName = name, EventKey = name.Replace(' ', '_').ToUpperInvariant(), EventCategory = category, EventType = type, Gender = gender, Environment = environment, EventSortOrder = sort,
        TimeSeconds = inches.HasValue ? null : 75.5, DistanceInches = inches, SeasonId = season, MeetDate = new DateTime(year, 5, 1),
        AthleteFirstName = relay is null ? "Ann" : null!, AthleteLastName = relay is null ? "Lee" : null!, RelayName = relay ?? ""
    };

    private static List<EventRowViewModel> Rows(RecordsPageViewModel page, string team, string season, string group) =>
        page.Views.Single(v => v.Team == team && v.Season == season).Groups.Single(g => g.Key == group).List.Rows;

    [Fact]
    public void Views_AreOutdoorFirst_AndLeaveOutTeamsWithoutRecords()
    {
        var page = RecordsPageBuilder.Build([Record("60M", EventCategory.Sprints, environment: Environment.Indoor), Record("100M", EventCategory.Sprints), Record("100M", EventCategory.Sprints, gender: Gender.Female)], Seasons, InSeason);

        page.Views.Select(v => v.Title).Should().Equal("Boys outdoor", "Girls outdoor", "Boys indoor");
    }

    [Fact]
    public void Row_LinksToTheEvent_WithTheHolderMarkAndYear()
    {
        var row = Rows(RecordsPageBuilder.Build([Record("400M", EventCategory.Sprints)], Seasons, InSeason), "boys", "outdoor", "sprints").Single();

        (row.Href, row.Name, row.Detail, row.Mark, row.Note, row.NoteIsAchievement).Should().Be(("/events/400m", "400M", "Ann Lee", "1:15.50", "2025", false));
    }

    [Fact]
    public void Events_WithoutAMark_AreLeftOut()
    {
        var empty = Record("200M", EventCategory.Sprints);
        empty.TimeSeconds = null;

        Rows(RecordsPageBuilder.Build([empty, Record("100M", EventCategory.Sprints)], Seasons, InSeason), "boys", "outdoor", "sprints").Should().ContainSingle();
    }

    [Theory]
    [InlineData("4x400M Relay", EventType.RunningRelay, "relays", "4x400M relay")]
    [InlineData("800M Sprint Medley", EventType.RunningRelay, "relays", "800M sprint medley")]
    [InlineData("Swedish Relay", EventType.RunningRelay, "relays", "Swedish relay")]
    [InlineData("2-Person Shot Put Relay", EventType.ThrowsRelay, "field-relays", "2-person shot put")]
    [InlineData("3-Person High Jump Relay", EventType.JumpRelay, "field-relays", "3-person high jump")]
    public void Relays_AreSplitIntoRunningAndField(string name, EventType type, string group, string expected)
    {
        var row = Rows(RecordsPageBuilder.Build([Record(name, EventCategory.Relays, type, relay: "Ann Lee|~|Bea Ray|~|Cat Ray")], Seasons, InSeason), "boys", "outdoor", group).Single();

        row.Name.Should().Be(expected);
        row.Detail.Should().Be("Lee, B. Ray, C. Ray");
    }

    [Fact]
    public void MixedRelay_IsInBothTeamsLists_ButCountedOnce()
    {
        var page = RecordsPageBuilder.Build(
            [Record("100M", EventCategory.Sprints), Record("100M", EventCategory.Sprints, gender: Gender.Female), Record("Mixed 4x400M Relay", EventCategory.Relays, EventType.RunningRelay, Gender.Mixed, season: 2, relay: "A B|~|C D")], Seasons, InSeason);

        Rows(page, "boys", "outdoor", "relays").Single().Name.Should().Be("Mixed 4x400M relay");
        Rows(page, "girls", "outdoor", "relays").Should().ContainSingle();
        page.Lede.Should().EndWith("One of them is from last season.");
    }

    [Fact]
    public void Groups_KeepPhoneOrder_AndEventsKeepTheirSortOrder()
    {
        var page = RecordsPageBuilder.Build(
            [Record("Shot Put", EventCategory.Throws, EventType.Field, inches: 500), Record("200M", EventCategory.Sprints, sort: 20), Record("100M", EventCategory.Sprints), Record("4x100M Relay", EventCategory.Relays, EventType.RunningRelay, relay: "A B")], Seasons, InSeason);

        page.Groups.Select(g => g.List.Title).Should().Equal("Sprints", "Relays", "Throws");
        Rows(page, "boys", "outdoor", "sprints").Select(r => r.Name).Should().Equal("100M", "200M");
        Rows(page, "boys", "outdoor", "throws").Single().Mark.Should().Be("41-08.00");
    }

    [Fact]
    public void New_MeansLastSeason_UntilThisSeasonHasARecord()
    {
        List<LeaderboardDto> records = [Record("100M", EventCategory.Sprints, season: 2, year: 2026), Record("200M", EventCategory.Sprints, sort: 20, season: 2, year: 2026), Record("400M", EventCategory.Sprints, sort: 30)];

        var before = RecordsPageBuilder.Build(records, Seasons, InSeason);
        before.Lede.Should().EndWith("Two of them are from last season.");
        Rows(before, "boys", "outdoor", "sprints").Select(r => r.Note).Should().Equal("New in 2026", "New in 2026", "2025");

        records[2] = Record("400M", EventCategory.Sprints, sort: 30, season: 3, year: 2027);
        var after = RecordsPageBuilder.Build(records, Seasons, InSeason);
        after.Lede.Should().EndWith("One of them is from this season.");
        Rows(after, "boys", "outdoor", "sprints").Select(r => r.Note).Should().Equal("2026", "2026", "New in 2027");
    }

    [Fact]
    public void OnceTheSeasonHasEnded_ItIsLastSeason()
    {
        var page = RecordsPageBuilder.Build([Record("100M", EventCategory.Sprints, season: 3, year: 2027)], Seasons, new DateTime(2027, 7, 1));

        page.Lede.Should().EndWith("One of them is from last season.");
        Rows(page, "boys", "outdoor", "sprints").Single().Note.Should().Be("New in 2027");
    }

    [Fact]
    public void NothingNew_OrNoCurrentSeason_SaysNothingAboutIt()
    {
        List<LeaderboardDto> old = [Record("100M", EventCategory.Sprints, season: 1)];

        RecordsPageBuilder.Build(old, Seasons, InSeason).Lede.Should().EndWith("the year it was set.");
        RecordsPageBuilder.Build(old, [], InSeason).Lede.Should().EndWith("the year it was set.");
    }
}
