using CloverleafTrack.Models;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Shared;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class MeetPageBuilderTests
{
    private static readonly DateTime Today = new(2026, 12, 23);
    private static int nextId;

    private static MeetPerformanceViewModel Mark(string who = "Ann Lee", string mark = "26.21", int? rank = null, int? relayRank = null, bool pr = false, bool sr = false, bool wasSr = false, bool broke = false, int? place = null,
        ResultStatus status = ResultStatus.Mark) => new()
    {
        PerformanceId = ++nextId, AthleteName = who, Performance = mark, AllTimeRank = sr ? 1 : rank, RelayRank = relayRank, IsPersonalBest = pr, IsSchoolRecord = sr, WasSchoolRecord = wasSr, BrokeRecord = broke, ResultStatus = status,
        Placings = place is { } p ? [new PerformancePlacingViewModel { Place = p }] : []
    };

    private static MeetEventGroupViewModel Event(string name, EventCategory category, params MeetPerformanceViewModel[] marks) => new()
    {
        EventName = name, EventKey = name.Replace(' ', '-').ToUpperInvariant(), EventCategory = category, Performances = marks.ToList(),
        EventType = name.Contains("4x") ? EventType.RunningRelay : name.Contains("Person") ? EventType.ThrowsRelay : EventType.Running
    };

    private static MeetDetailsViewModel Meet(string name = "2026 Metro Championships", int year = 2026) => new()
    {
        Name = name, Date = new DateTime(year, 5, 16), LocationName = "Woodridge High School", LocationCity = "Peninsula", LocationState = "OH", MeetType = MeetType.Invitational, Environment = Environment.Outdoor
    };

    private static MeetPageViewModel Girls(params MeetEventGroupViewModel[] events)
    {
        var meet = Meet();
        meet.GirlsEvents = events.ToList();
        return MeetPageBuilder.Build(meet, Today);
    }

    [Fact]
    public void Rounds_InAYardRace_KeepTheirTenths()
    {
        var mark = Mark(place: 1);
        mark.RoundSeries = new PerformanceRoundSeriesViewModel { Rounds = [new() { Round = 1, TimeSeconds = 21.7, IsBest = true }, new() { Round = 3, TimeSeconds = 22.3 }] };

        Girls(Event("220 Yards", EventCategory.Sprints, mark)).Teams[0].Groups[0].Results[0].Series.Select(s => s.Text).Should().Equal("Prelim 21.7", "Final 22.3");
        Row(mark).Series.Select(s => s.Text).Should().Equal("Prelim 21.70", "Final 22.30");
    }

    private static MeetResultViewModel Row(params MeetPerformanceViewModel[] marks) => Girls(Event("200M", EventCategory.Sprints, marks)).Teams[0].Groups[0].Results[0];

    [Fact]
    public void Lede_CountsTopTens_RelaysIncluded_AndPersonalRecords()
    {
        Girls(Event("200M", EventCategory.Sprints, Mark(rank: 4, pr: true), Mark(rank: 11, pr: true)), Event("4x100M Relay", EventCategory.Relays, Mark("Ann Lee|~|Bea Ray", relayRank: 4)))
            .Lede.Should().Be("Two marks are in the all-time top 10, and two were personal records.");
    }

    [Fact]
    public void Lede_LeadsWithRecords_AndIsStillASentenceWithOneOfEach()
    {
        Girls(Event("200M", EventCategory.Sprints, Mark(sr: true, broke: true, pr: true))).Lede.Should().Be("One school record fell, and one mark was a personal record.");
        Girls(Event("200M", EventCategory.Sprints, Mark(pr: true))).Lede.Should().Be("One personal record.");
        Girls(Event("200M", EventCategory.Sprints, Mark(), Mark())).Lede.Should().Be("2 results on file.");
    }

    [Fact]
    public void Lede_StartsWithTheTeamResult_WhenThereIsOne()
    {
        var meet = Meet();
        meet.GirlsEvents = [Event("200M", EventCategory.Sprints, Mark(pr: true))];
        meet.TeamResult = new TeamResultViewModel { Entries = [new TeamResultEntryViewModel { Gender = Gender.Female, OurScore = 102, OpponentScore = 30, IsDualStyle = true }] };

        MeetPageBuilder.Build(meet, Today).Lede.Should().Be("Girls won 102–30. One personal record.");
    }

    [Fact]
    public void OlderMeets_DoNotCountPersonalRecords()
    {
        var meet = Meet("2005 Elk Relays", 2005);
        meet.GirlsEvents = [Event("200M", EventCategory.Sprints, Mark(pr: true))];

        MeetPageBuilder.Build(meet, Today).Lede.Should().Be("1 result on file.");
    }

    [Theory]
    [InlineData(2026, "https://www.athletic.net/TrackAndField/meet/637822", "Official results on athletic.net")]
    [InlineData(2027, "https://www.athletic.net/TrackAndField/meet/677230", "Meet page on athletic.net")]
    [InlineData(2027, null, null)]
    public void TheOfficialLink_OnlyPromisesResultsOnceTheMeetHasHappened(int year, string? url, string? text)
    {
        var meet = Meet(year: year);
        meet.OfficialResultsUrl = url;
        MeetPageBuilder.Build(meet, Today).OfficialLinkText.Should().Be(text);
    }

    [Fact]
    public void TheOfficialLink_SaysResultsFromTheDayOfTheMeet()
    {
        var meet = Meet();
        meet.OfficialResultsUrl = "https://oh.milesplit.com/meets/698212";
        MeetPageBuilder.Build(meet, meet.Date.Date).OfficialLinkText.Should().Be("Official results on oh.milesplit.com");
    }

    [Fact]
    public void WithoutResults_ItSaysWhy()
    {
        MeetPageBuilder.Build(Meet(), Today).Lede.Should().Be("No results on file yet.");
        MeetPageBuilder.Build(Meet(year: 2027), Today).Lede.Should().Be("Results will be here after the meet.");
    }

    [Fact]
    public void UnknownMeet_OnlyHasAYear()
    {
        var meet = Meet("1986 Unknown Meet", 1986);
        meet.BoysEvents = [Event("200M", EventCategory.Sprints, Mark(), Mark())];
        var page = MeetPageBuilder.Build(meet, Today);

        (page.Heading, page.Lede, page.WhenAndWhere).Should().Be(("Meet not on file, 1986", "2 marks from 1986. Which meet they came from isn’t on file.", null));
    }

    [Fact]
    public void WhenAndWhere_SkipsWhatIsMissing_AndSaysIndoors()
    {
        MeetPageBuilder.Build(Meet(), Today).WhenAndWhere.Should().Be("May 16, 2026, at Woodridge High School in Peninsula.");

        var meet = Meet();
        (meet.LocationName, meet.LocationCity, meet.Environment, meet.HandTimed) = ("Unknown Location", "Unknown", Environment.Indoor, true);
        MeetPageBuilder.Build(meet, Today).WhenAndWhere.Should().Be("May 16, 2026, indoors. Hand-timed.");

        meet = Meet();
        meet.LocationName = "Oberlin College";
        meet.LocationCity = "Oberlin";
        MeetPageBuilder.Build(meet, Today).WhenAndWhere.Should().Be("May 16, 2026, at Oberlin College.");
    }

    [Fact]
    public void Best_TakesThreeTopTens_ThenWins_ThenTheRest_AndShowsThemByRank()
    {
        var page = Girls(
            Event("200M", EventCategory.Sprints, Mark("A A", rank: 9), Mark("B B", rank: 4, place: 3), Mark("C C", rank: 5), Mark("D D", rank: 8)),
            Event("Pole Vault", EventCategory.Jumps, Mark("E E", place: 1)),
            Event("4x400M Relay", EventCategory.Relays, Mark("F One|~|G Two", place: 1)));

        page.Best.Select(b => (b.People[0].Name, b.Achievement, b.Place)).Should().Equal(
            ("B B", "4th all-time", null), ("C C", "5th all-time", null), ("D D", "8th all-time", null), ("E E", null, "Won"), ("One", null, "Won"));
        (page.Best[0].Event, page.Best[0].Detail).Should().Be(("Girls 200M", "third place"));
        page.Best[4].Event.Should().Be("Girls 4x400M relay");
    }

    [Fact]
    public void Best_NeverCutsARecord()
    {
        Girls(Event("200M", EventCategory.Sprints, Enumerable.Range(0, 7).Select(_ => Mark(wasSr: true)).Append(Mark(sr: true)).Append(Mark(rank: 2)).ToArray()))
            .Best.Select(b => b.Achievement).Should().Equal(Enumerable.Repeat("School record then", 7).Prepend("School record"));
    }

    [Fact]
    public void Best_IsLeftOut_ForOneResult_AndWhenTheMeetIsNotOnFile()
    {
        Girls(Event("200M", EventCategory.Sprints, Mark(sr: true))).Best.Should().BeEmpty();

        var meet = Meet("1986 Unknown Meet", 1986);
        meet.GirlsEvents = [Event("200M", EventCategory.Sprints, Mark(sr: true), Mark(rank: 2))];
        MeetPageBuilder.Build(meet, Today).Best.Should().BeEmpty();
    }

    [Fact]
    public void Best_LeavesOutWinsAgainstOneSchool()
    {
        var win = Mark();
        win.Placings = [new PerformancePlacingViewModel { Place = 1, OpponentSchoolName = "Norton" }];

        Girls(Event("200M", EventCategory.Sprints, win, Mark())).Best.Should().BeEmpty();
    }

    [Fact]
    public void Result_NotesAchievementsThenPlace()
    {
        (Row(Mark(rank: 9, pr: true, place: 4)) is var a && (a.Achievement, a.Place) == ("PR, 9th all-time", "4th")).Should().BeTrue();
        (Row(Mark(sr: true, pr: true, place: 1)) is var b && (b.Achievement, b.Place) == ("School record", "won")).Should().BeTrue();
        (Row(Mark(rank: 3, wasSr: true)) is var c && (c.Achievement, c.Place) == ("School record then, 3rd all-time", null)).Should().BeTrue();
        (Row(Mark(rank: 12, place: 1)) is var d && (d.Achievement, d.Place) == (null, "Won")).Should().BeTrue();
    }

    [Fact]
    public void Result_SaysInTheFinal_WhenAnEarlierRoundWasFaster()
    {
        var mark = Mark(mark: "1:03.19", place: 8);
        mark.RoundSeries = new PerformanceRoundSeriesViewModel { Rounds = [new() { Round = 2, TimeSeconds = 63.19, IsBest = true }, new() { Round = 3, TimeSeconds = 64.78 }] };
        var row = Row(mark);

        row.Place.Should().Be("8th in the final");
        row.Series.Select(s => (s.Text, s.IsBest)).Should().Equal(("Semi 1:03.19", true), ("Final 1:04.78", false));
    }

    [Fact]
    public void Result_AgainstTwoSchools_NamesThem()
    {
        var mark = Mark();
        mark.Placings = [new() { Place = 1, OpponentSchoolName = "Norton" }, new() { Place = 3, OpponentSchoolName = "Springfield" }];
        (Row(mark).Detail, Row(mark).Place).Should().Be(("1st against Norton, 3rd against Springfield", null));

        mark.Placings[1].Place = 1;
        Row(mark).Detail.Should().Be("won against everyone");
    }

    [Fact]
    public void Result_WithOnePlaceAtADoubleDual_StillNamesTheSchool()
    {
        var both = Mark();
        both.Placings = [new() { Place = 1, OpponentSchoolName = "Norton" }, new() { Place = 1, OpponentSchoolName = "Springfield" }];
        var one = Mark(pr: true);
        one.Placings = [new() { Place = 1, OpponentSchoolName = "Springfield" }];

        var rows = Girls(Event("100M", EventCategory.Sprints, both, one)).Teams[0].Groups[0].Results;

        rows.Select(r => (r.Detail, r.Achievement, r.Place)).Should().Equal(("won against everyone", null, null), ("1st against Springfield", "PR", null));
    }

    [Fact]
    public void Result_AgainstOneSchool_DoesNotNeedItsName()
    {
        var mark = Mark();
        mark.Placings = [new() { Place = 1, OpponentSchoolName = "New London" }];

        (Row(mark).Detail, Row(mark).Place).Should().Be((null, "Won"));
    }

    [Fact]
    public void Result_WithoutAMark_SaysWhatHappened()
    {
        var row = Row(Mark(mark: "DNF", status: ResultStatus.DidNotFinish));

        (row.Mark, row.HasMark).Should().Be(("Did not finish", false));
        Row(Mark(mark: "NM", status: ResultStatus.NoMark)).Mark.Should().Be("No mark");
    }

    [Fact]
    public void Relay_ListsLastNames_LinkedByFullName()
    {
        var row = Girls(Event("4x100M Relay", EventCategory.Relays, Mark("Mary Ann Lee|~|Bea Ray"))).Teams[0].Groups.Single().Results.Single();

        row.People.Should().Equal(new MeetPersonViewModel("Ann Lee", "mary-ann-lee"), new MeetPersonViewModel("Ray", "bea-ray"));
        (row.Event, row.EventHref).Should().Be(("4x100M", "/events/4x100m-relay"));
    }

    [Fact]
    public void Lede_ARecordOnlyFell_WhenItBeatAnEarlierMark()
    {
        Girls(Event("200M", EventCategory.Sprints, Mark(sr: true))).Lede.Should().Be("One school record was set.");
        Girls(Event("200M", EventCategory.Sprints, Mark(wasSr: true))).Lede.Should().Be("One school record was set.");
        Girls(Event("200M", EventCategory.Sprints, Mark(sr: true, broke: true), Mark(wasSr: true))).Lede.Should().Be("Two school records were set.");
        Girls(Event("200M", EventCategory.Sprints, Mark(sr: true, broke: true), Mark(wasSr: true, broke: true))).Lede.Should().Be("Two school records fell.");
    }

    [Fact]
    public void MixedRelay_IsInBothTeams_ButCountedOnce()
    {
        var meet = Meet();
        meet.GirlsEvents = [Event("200M", EventCategory.Sprints, Mark())];
        meet.BoysEvents = [Event("200M", EventCategory.Sprints, Mark())];
        meet.MixedEvents = [Event("4x400M Relay", EventCategory.Relays, Mark("Ann Lee|~|Bo Ray", sr: true, broke: true))];
        var page = MeetPageBuilder.Build(meet, Today);

        page.Teams.Select(t => t.Groups.Last().Results.Single().Event).Should().Equal("Mixed 4x400M", "Mixed 4x400M");
        page.Lede.Should().Be("One school record fell.");
        page.Best.Should().ContainSingle().Which.Event.Should().Be("Mixed 4x400M relay");
    }

    [Fact]
    public void Groups_PutFieldRelaysOnTheirOwn_AndEmptyTeamsAreLeftOut()
    {
        var page = Girls(Event("Discus", EventCategory.Throws, Mark()), Event("3-Person Discus Relay", EventCategory.Relays, Mark("A A|~|B B|~|C C")), Event("4x100M Relay", EventCategory.Relays, Mark("A A|~|B B")));

        page.Teams.Should().ContainSingle();
        page.Teams[0].Groups.Select(g => g.Title).Should().Equal("Relays", "Throws", "Field event relays");
        page.Teams[0].Groups[2].Results[0].Event.Should().Be("3-person discus");
    }

    [Fact]
    public void SeriesNote_NamesOnlyWhatIsThere_AndExplainsDashes()
    {
        var mark = Mark();
        mark.AttemptSeries = new PerformanceAttemptSeriesViewModel { Attempts = [new() { AttemptNumber = 1, IsPass = true }, new() { AttemptNumber = 2, DistanceInches = 400, IsBest = true }] };

        Girls(Event("Discus", EventCategory.Throws, mark)).SeriesNote.Should().Be("Series are shown where they’re on file. The mark that counts is highlighted. A dash is an attempt whose mark wasn’t recorded.");
        Girls(Event("200M", EventCategory.Sprints, Mark())).SeriesNote.Should().BeNull();
    }

    [Theory]
    [InlineData(MeetScoreBasis.Full, "three parts")]
    [InlineData(MeetScoreBasis.PeakOnly, "can’t be compared with newer meets")]
    [InlineData(MeetScoreBasis.ImprovementOnly, "JV meet")]
    public void Strength_ExplainsHowThisMeetWasScored(MeetScoreBasis basis, string expected)
    {
        var meet = Meet();
        meet.MeetScore = new MeetScoreViewModel { Score = 78.4, Basis = basis, Peak = 97, Depth = 80, Improvement = 50 };
        var strength = MeetPageBuilder.Build(meet, Today).Strength!;

        strength.Score.Should().Be(78);
        string.Join(" ", strength.Explanation).Should().Contain(expected);
    }

    [Fact]
    public void PlaceWithoutAMark_ShowsThePlace_BelowTheMarks()
    {
        var rows = Girls(Event("100 Yards", EventCategory.Sprints,
            Mark("Third Kid", place: 3, status: ResultStatus.NotOnFile), Mark("Second Kid", place: 2, status: ResultStatus.NotOnFile), Mark("First Kid", "10.4", place: 1))).Teams[0].Groups[0].Results;

        rows.Select(r => (r.Mark, r.Place, r.HasMark)).Should().Equal(("10.4", "Won", true), ("2nd", "Time not on file", false), ("3rd", "Time not on file", false));
    }

    [Theory]
    [InlineData("High Jump", "Height not on file")]
    [InlineData("Pole Vault", "Height not on file")]
    [InlineData("Discus", "Distance not on file")]
    public void PlaceWithoutAMark_SaysWhatIsMissing(string name, string expected)
    {
        var ev = Event(name, EventCategory.Throws, Mark(place: 2, status: ResultStatus.NotOnFile));
        ev.IsFieldEvent = true;
        Girls(ev).Teams[0].Groups[0].Results[0].Place.Should().Be(expected);
    }

    [Fact]
    public void Source_SaysWhichIssue_AndOnlyShowsItsOwnImages()
    {
        var meet = Meet();
        meet.Sources =
        [
            new MeetSource { Publication = "The Lodi Advertiser", PublishedOn = new DateTime(1974, 4, 24), Page = "16", Url = "https://example.org/p", HeldBy = "Town Library", ImagePath = "/img/clippings/a.webp" },
            new MeetSource { Publication = "Coach’s notebook", Page = "4", ImagePath = "//elsewhere.example/a.png" }
        ];
        var sources = MeetPageBuilder.Build(meet, Today).Sources;

        sources[0].Should().BeEquivalentTo(new { Issue = "April 24, 1974, page 16", Short = "The Lodi Advertiser, April 24, 1974", LinkText = "See the page at the Town Library", ImagePath = "/img/clippings/a.webp" });
        sources[1].Should().BeEquivalentTo(new { Issue = "Page 4", Short = "Coach’s notebook", LinkText = (string?)null, ImagePath = (string?)null });
    }
}
