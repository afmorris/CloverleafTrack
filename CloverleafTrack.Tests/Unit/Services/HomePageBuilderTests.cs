using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Home;
using CloverleafTrack.ViewModels.Meets;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class HomePageBuilderTests
{
    private static readonly DateTime Winter = new(2026, 12, 23);
    private static readonly DateTime Practice = new(2027, 2, 22);
    private static readonly DateTime MeetDay = new(2026, 5, 23);   // a Saturday
    private static int nextId;

    private static MeetListItemViewModel Item(int id, string name, DateTime date, int marks) =>
        new() { Id = id, Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-'), Date = date, PerformanceCount = marks, LocationCity = "Akron" };

    private static MeetsIndexViewModel Index(params MeetListItemViewModel[] upcoming) => new()
    {
        Seasons =
        [
            new SeasonMeetsViewModel
            {
                SeasonName = "2025-2026", StartDate = new DateTime(2025, 12, 1), EndDate = new DateTime(2026, 6, 30), TotalPRs = 440, SchoolRecordEvents = 14,
                Meets = [Item(1, "2026 Division III District Track Meet", MeetDay, 48), .. upcoming.Where(u => u.Date.Year == 2026)]
            },
            new SeasonMeetsViewModel { SeasonName = "2026-2027", StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2027, 6, 30), Meets = upcoming.Where(u => u.Date.Year == 2027).ToList() }
        ]
    };

    private static LatestMeetDto Latest => new() { Id = 1, Name = "2026 Division III District Track Meet", Date = MeetDay, SeasonName = "2025-2026", SeasonAthletes = 81 };

    private static HomePageViewModel Between(DateTime today, DateTime? practice = null, List<RecordBreakDto>? records = null, List<ReturningMarkDto>? returning = null, params MeetListItemViewModel[] upcoming) =>
        HomePageBuilder.Build(new HomePageData { Index = Index(upcoming), Latest = Latest, FirstPractice = practice, Records = records ?? [], Returning = returning ?? [] }, today);

    private static MeetPerformanceViewModel Perf(string who, int? rank = null, bool pr = false, bool sr = false) =>
        new() { PerformanceId = ++nextId, AthleteName = who, Performance = "10.00", AllTimeRank = sr ? 1 : rank, IsPersonalBest = pr, IsSchoolRecord = sr };

    private static HomePageViewModel After(DateTime today, List<RecordBreakDto>? records = null, TeamResultViewModel? team = null, params (EventCategory Category, MeetPerformanceViewModel[] Marks)[] events) =>
        HomePageBuilder.Build(new HomePageData
        {
            Index = Index(), Latest = Latest, LatestSlug = "districts", Records = records ?? [],
            LatestDetails = new MeetDetailsViewModel
            {
                Name = Latest.Name, Date = MeetDay, TeamResult = team,
                GirlsEvents = events.Select(e => new MeetEventGroupViewModel { EventName = e.Category.ToString(), EventKey = "X", EventCategory = e.Category, EventType = EventType.Running, Performances = e.Marks.ToList() }).ToList()
            }
        }, today);

    private static RecordBreakDto Break(int eventId = 1, string who = "Caleb Neville", double time = 569.91, double? old = 572.6, int oldYear = 1986, DateTime? date = null, int meetId = 1) => new()
    {
        MeetId = meetId, MeetName = Latest.Name, MeetDate = date ?? MeetDay, EventId = eventId, EventName = "3200M", EventKey = "BOYS_OUTDOOR_3200M", EventType = EventType.Running, EventCategory = EventCategory.Distance,
        Environment = Environment.Outdoor, Gender = Gender.Male, TimeSeconds = time, AthleteName = who, OldTimeSeconds = old, OldDate = old == null ? null : new DateTime(oldYear, 5, 1)
    };

    private static ReturningMarkDto Returning(string? who, int rank, int athletes = 100, int marks = 500, Environment environment = Environment.Outdoor, string name = "200M", string? relay = null) => new()
    {
        EventName = name, EventKey = "GIRLS_X", Environment = environment, Gender = Gender.Female, TimeSeconds = 26.52, Rank = rank, EventAthletes = athletes, EventMarks = marks,
        AthleteName = who, GraduationYear = who == null ? null : 2029, RelayNames = relay
    };

    // ---- between seasons

    [Fact]
    public void WaitingForPractice_ItSaysWhen_AndShowsTheLastSeason()
    {
        var page = Between(Winter, Practice);

        (page.Heading, page.Lede).Should().Be(("Practice starts February 22.", "Until then, here’s the season Cloverleaf just had."));
        (page.ActionText, page.ActionHref).Should().Be(("See the 2025–26 season", "/seasons/2025-2026/wrap"));
        page.Counts.Should().Equal(new("440", "personal records"), new("14", "school records", true), new("81", "athletes"), new("1", "meet"));
    }

    [Fact]
    public void AMeetBeforePractice_ComesFirst()
    {
        var page = Between(Winter, Practice, upcoming: Item(9, "2027 Akron Rust Buster", new DateTime(2027, 1, 9), 0));

        page.Heading.Should().Be("The first meet is January 9.");
        page.Lede.Should().Be("It’s the Akron Rust Buster in Akron. Until then, here’s the season Cloverleaf just had.");
        page.Upcoming.Should().ContainSingle().Which.Detail.Should().Be("Saturday, January 9. Akron");
    }

    [Fact]
    public void OnTheDayPracticeStarts_NothingIsUntilThen()
    {
        var page = Between(Practice, Practice);
        (page.Heading, page.Lede).Should().Be(("Practice starts February 22.", "Here’s the season Cloverleaf just had."));
    }

    [Fact]
    public void APastPracticeDate_IsNotMentioned() =>
        Between(new DateTime(2027, 3, 1), Practice).Heading.Should().Be("The 2025–26 season is over.");

    [Fact]
    public void Records_StartWithTheOldestOneBroken_OncePerEvent()
    {
        var page = Between(Winter, Practice, records:
        [
            Break(1, "First Break", 571, 572.6, 1986, new DateTime(2026, 4, 1)), Break(1, "Caleb Neville", 569.91, 571, 2026),
            Break(2, "New Event", old: null), Break(3, "A A", oldYear: 2024), Break(4, "B B", oldYear: 2016), Break(5, "C C", oldYear: 2025)
        ]);

        page.Records.Select(r => r.Name).Should().Equal("Caleb Neville", "B B", "A A", "C C");
        page.Records[0].Detail.Should().Be("Boys 3200M, at Districts. The old record stood since 1986.");
        page.Records[2].Detail.Should().Be("Boys 3200M, at Districts");
        page.RecordsNote.Should().Be("The longest-standing records broken last season.");
    }

    [Fact]
    public void Returning_ShowsEachAthleteOnce_AndSkipsPlacesInTinyEvents()
    {
        var page = Between(Winter, returning:
        [
            Returning("Ann Lee", 5), Returning("Ann Lee", 2, environment: Environment.Indoor), Returning("Tiny Event", 3, athletes: 7),
            Returning("Bea Ray", 1, athletes: 3, name: "Triple Jump"), Returning("Cy Fox", 7, environment: Environment.Indoor, name: "60M")
        ]);

        page.Returning.Select(r => (r.Name, r.Detail, r.Achievement)).Should().Equal(
            ("Bea Ray", "Sophomore, triple jump", "School record"), ("Ann Lee", "Sophomore, 200M", "5th all-time"), ("Cy Fox", "Sophomore, indoor 60M", "7th all-time"));
    }

    [Fact]
    public void Returning_IncludesRecordRelays_WhenEveryoneIsBack()
    {
        var page = Between(Winter, returning: [Returning(null, 1, name: "2-Person High Jump Relay", relay: "Ann Lee|~|Bea Ray"), Returning(null, 1, marks: 900, name: "4x200M Relay", relay: "A Lee|~|B Ray|~|C Fox|~|D Orr")]);

        page.Returning.Select(r => (r.Name, r.Detail, r.Href)).Should().Equal(
            ("Lee, Ray, Fox, Orr", "Girls 4x200M relay, all four back", "/events/girls_x"), ("Lee, Ray", "Girls 2-person high jump relay, both back", "/events/girls_x"));
    }

    [Theory]
    [InlineData(2026, 7, 31, 2026)]
    [InlineData(2026, 8, 1, 2027)]
    [InlineData(2027, 1, 5, 2027)]
    public void GraduatingYear_ChangesWithTheSchoolYear(int y, int m, int d, int expected) => HomePageBuilder.GraduatingYear(new DateTime(y, m, d)).Should().Be(expected);

    // ---- after a meet

    [Theory]
    [InlineData(23, "on Saturday")]   // never "today": the live copy is read the next day
    [InlineData(28, "on Saturday")]
    [InlineData(29, "on May 23")]
    public void OneRecord_IsTheHeadline_AndIsNotRepeated(int day, string when)
    {
        var page = After(new DateTime(2026, 5, day), [Break()], null, (EventCategory.Distance, [Perf("Caleb Neville", sr: true, pr: true), Perf("Gavin Forbes", rank: 5, pr: true)]));

        page.Heading.Should().Be($"A record from 1986 fell {when}.");
        page.Lede.Should().Be("Caleb Neville ran 9:29.91 in the boys 3200M at the Division III District meet, 2.69 seconds faster than the old school record.");
        page.Best.Should().ContainSingle().Which.People[0].Name.Should().Be("Gavin Forbes");
        page.PersonalRecords.Should().BeEmpty();
        page.Counts.Should().Equal(new("1", "school record", true), new("2", "personal records"), new("2", "marks in the all-time top 10"), new("2", "performances"));
    }

    [Fact]
    public void SeveralRecords_AreCounted_AndStayInTheList()
    {
        var page = After(MeetDay.AddDays(1), [Break(1), Break(2)], null, (EventCategory.Distance, [Perf("A A", sr: true), Perf("B B", sr: true)]));

        (page.Heading, page.Lede).Should().Be(("Two school records fell on Saturday.", "That was at the Division III District meet."));
        page.Best.Should().HaveCount(2);
    }

    [Fact]
    public void RecordsFromOtherMeets_AreNotThisMeetsNews() =>
        After(MeetDay, [Break(meetId: 2)], null, (EventCategory.Sprints, [Perf("A A", pr: true), Perf("B B")])).Heading.Should().Be("One personal record on Saturday.");

    [Fact]
    public void WithoutRecords_TopTensThenResultsLead()
    {
        var team = new TeamResultViewModel { Entries = [new TeamResultEntryViewModel { Gender = Gender.Female, OurScore = 102, OpponentScore = 30, IsDualStyle = true }] };

        var top = After(MeetDay, null, team, (EventCategory.Sprints, [Perf("A A", rank: 4), Perf("B B")]));
        (top.Heading, top.Lede).Should().Be(("One mark made the all-time top 10 on Saturday.", "That was at the Division III District meet. Girls won 102–30."));

        After(MeetDay, null, team, (EventCategory.Sprints, [Perf("A A"), Perf("B B")])).Heading.Should().Be("Division III District meet results are in.");
    }

    [Fact]
    public void PersonalRecords_TakeTurnsBetweenEventGroups()
    {
        var page = After(MeetDay, null, null,
            (EventCategory.Sprints, Enumerable.Range(0, 9).Select(i => Perf($"Sprinter {i}", pr: true)).ToArray()), (EventCategory.Throws, [Perf("Thrower One", pr: true)]));

        page.PersonalRecords.Should().HaveCount(8);
        page.PersonalRecords[1].People[0].Name.Should().Be("Thrower One");
        page.PersonalRecordsNote.Should().Be("Eight of the day’s ten.");
    }

    [Fact]
    public void AMeetStopsBeingNews_AfterTwoWeeks_OrFourMidSeason()
    {
        HomePageBuilder.IsRecent(Latest, Index(), MeetDay.AddDays(14)).Should().BeTrue();
        HomePageBuilder.IsRecent(Latest, Index(), MeetDay.AddDays(15)).Should().BeFalse();

        var more = Index(Item(5, "2026 Late Meet", new DateTime(2026, 6, 25), 0));
        HomePageBuilder.IsRecent(Latest, more, MeetDay.AddDays(28)).Should().BeTrue();
        HomePageBuilder.IsRecent(Latest, more, MeetDay.AddDays(29)).Should().BeFalse();
        HomePageBuilder.IsRecent(null, more, MeetDay).Should().BeFalse();
    }

    [Fact]
    public void AFirstMarkInAnEvent_WasSet_NothingFell()
    {
        var one = After(MeetDay, [Break(old: null)], null, (EventCategory.Distance, [Perf("Caleb Neville", sr: true)]));
        (one.Heading, one.Lede).Should().Be(("A new school record was set on Saturday.", "Caleb Neville ran 9:29.91 in the boys 3200M at the Division III District meet, Cloverleaf’s first mark in the event."));

        After(MeetDay, [Break(1), Break(2, old: null)]).Heading.Should().Be("Two school records were set on Saturday.");
        Between(Winter, records: [Break(1), Break(2, old: null)]).RecordsTitle.Should().Be("New school records");
        Between(Winter, records: [Break(1)]).RecordsTitle.Should().Be("Records that fell");
    }

    [Fact]
    public void AQuietSunday_DoesNotHideSaturdaysRecords()
    {
        LatestMeetDto Meet(int id, int day, bool record = false, bool top = false, bool pr = false) => new() { Id = id, Name = $"Meet {id}", Date = new DateTime(2026, 2, day), HasRecord = record, HasTopTen = top, HasPersonalRecord = pr };

        HomePageBuilder.Pick([Meet(2, 8, pr: true), Meet(1, 7, record: true)])!.Id.Should().Be(1);
        HomePageBuilder.Pick([Meet(2, 10, pr: true), Meet(1, 7, record: true)])!.Id.Should().Be(2);
        HomePageBuilder.Pick([Meet(2, 8, pr: true), Meet(1, 8, top: true)])!.Id.Should().Be(1);
        HomePageBuilder.Pick([Meet(2, 8), Meet(1, 7)])!.Id.Should().Be(2);
        HomePageBuilder.Pick([]).Should().BeNull();
    }

    [Fact]
    public void AMeetWithNothingToList_ShowsTheSeasonsRecords_WithoutTheHeadlineOne()
    {
        var page = After(MeetDay, [Break(1), Break(2, "Old News", meetId: 2)], null, (EventCategory.Distance, [Perf("Caleb Neville", sr: true)]));

        page.Best.Should().BeEmpty();
        page.Records.Should().ContainSingle().Which.Name.Should().Be("Old News");
    }

    [Fact]
    public void PersonalRecordsAlreadyListed_AreAccountedFor() =>
        After(MeetDay, null, null, (EventCategory.Sprints, [Perf("Ann Lee", rank: 4, pr: true), Perf("Bea Ray", pr: true)])).PersonalRecordsNote.Should().Be("With Lee, that makes two.");

    [Theory]
    [InlineData(2026, 1, 28)]
    [InlineData(2026, 3, 20)]
    public void AnEmptySchedule_MidSeason_IsNotTheEnd(int y, int m, int d)
    {
        var latest = Latest;
        latest.Date = new DateTime(2025, 12, 20);
        var index = Index();
        index.Seasons[0].Meets[0].Date = latest.Date;
        var page = HomePageBuilder.Build(new HomePageData { Index = index, Latest = latest, Records = [Break()], Returning = [Returning("Ann Lee", 5)] }, new DateTime(y, m, d));

        (page.Heading, page.Lede).Should().Be(("The 2025–26 season is underway.", "Here’s how it’s going. The next meets aren’t posted yet."));
        page.Returning.Should().BeEmpty();
    }

    [Fact]
    public void FromJune_AnEmptySchedule_IsTheEnd() => Between(new DateTime(2026, 6, 22)).Heading.Should().Be("The 2025–26 season is over.");

    [Fact]
    public void MidSeasonBreak_TalksAboutTheSeasonSoFar()
    {
        var page = Between(new DateTime(2026, 6, 22), returning: [Returning("Ann Lee", 5)], upcoming: Item(5, "2026 Late Meet", new DateTime(2026, 6, 25), 0));

        (page.Heading, page.Lede).Should().Be(("The next meet is June 25.", "It’s the Late Meet in Akron. Until then, here’s the season so far."));
        page.Returning.Should().BeEmpty();
    }
}
