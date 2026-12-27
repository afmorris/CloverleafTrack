using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Seasons;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class SeasonWrapPageBuilderTests
{
    private const string State = "2026 OHSAA Division III State Track and Field Championships";
    private static readonly DateTime Winter = new(2026, 12, 23);

    private static SeasonWrapViewModel Wrap(Action<SeasonWrapViewModel>? change = null)
    {
        var wrap = new SeasonWrapViewModel
        {
            Name = "2025-2026", StartDate = new DateTime(2025, 12, 1), EndDate = new DateTime(2026, 6, 30), ThroughDate = new DateTime(2026, 5, 5),
            Meets = 1, Results = 50, PRs = 440, AthletesWithPRs = 75, SchoolRecordsSet = 14, AthletesCompeted = 81
        };
        change?.Invoke(wrap);
        return wrap;
    }

    private static SeasonMeetsViewModel Season(params MeetListItemViewModel[] more) => new()
    {
        SeasonName = "2025-2026", StartDate = new DateTime(2025, 12, 1), EndDate = new DateTime(2026, 6, 30),
        Meets = [new() { Name = "A Dual", Date = new DateTime(2026, 5, 5), PerformanceCount = 50 }, new() { Name = "B Dual", Date = new DateTime(2026, 5, 6), PerformanceCount = 5 }, .. more]
    };

    private static RecordBreakDto Break(int eventId, int? oldYear, string name = "3200M") => new()
    {
        EventId = eventId, EventName = name, Gender = Gender.Male, Environment = Environment.Outdoor, MeetDate = new DateTime(2026, 5, 23), OldDate = oldYear is { } y ? new DateTime(y, 5, 1) : null
    };

    private static SeasonPlaceDto Place(int place, string meet = State, string name = "4x400M Relay") => new() { MeetName = meet, EventName = name, Gender = Gender.Female, Environment = Environment.Outdoor, Place = place };

    private static SeasonWrapPageViewModel Build(SeasonWrapViewModel wrap, List<RecordBreakDto>? breaks = null, List<SeasonPlaceDto>? places = null, DateTime? today = null, params MeetListItemViewModel[] more) =>
        SeasonWrapPageBuilder.Build(wrap, Season(more), breaks ?? [], places ?? [], today ?? Winter);

    [Fact]
    public void TheSummary_NamesState_TheOldestRecord_AndPersonalRecords() =>
        Build(Wrap(), [Break(1, 2024, "100M"), Break(2, 1986), Break(3, null, "Discus")], [Place(3)]).Lede.Should().Be(
            "Third place at State in the girls 4x400M relay, a boys 3200M record from 1986 and one other broken, and 75 athletes who set a personal record.");

    [Fact]
    public void OtherRecordsBroken_AreCounted_WithoutFirstMarks() =>
        Build(Wrap(), [.. Enumerable.Range(1, 26).Select(i => Break(i, 1986 + i)), Break(99, null)]).Lede.Should().Contain("record from 1987 and 25 others broken");

    [Fact]
    public void ASeasonWithoutResults_IsNotCanonicalAtItsWrap()
    {
        Wrap(w => { w.Meets = 0; w.Results = 0; }).CanonicalUrl.Should().Be("/seasons/2025-2026");
        Wrap().CanonicalUrl.Should().Be("/seasons/2025-2026/wrap");
    }

    [Fact]
    public void ARecordBrokenTwice_IsDatedByTheFirstBreak() =>
        Build(Wrap(), [Break(1, 1986), Break(1, 2026)]).Lede.Should().StartWith("A boys 3200M record from 1986 broken and 75 athletes");

    [Fact]
    public void AMixedRelay_IsNotCalledMixedTwice()
    {
        var record = Break(1, 1986, "Mixed 4x400M Relay");
        record.Gender = Gender.Mixed;
        Build(Wrap(), [record]).Lede.Should().StartWith("A mixed 4x400M relay record from 1986 broken");
    }

    [Theory]
    [InlineData(new[] { 1 }, "A State title in the girls 4x400M relay, ")]
    [InlineData(new[] { 1, 1, 2 }, "Two State titles, ")]
    [InlineData(new[] { 8, 12 }, "Eighth place at State in the girls 4x400M relay, ")]
    [InlineData(new[] { 9 }, "14 school records set and ")]
    public void StatePlaces_CountFromThePodium(int[] places, string start) =>
        Build(Wrap(), places: places.Select(p => Place(p)).ToList()).Lede.Should().StartWith(start);

    [Theory]
    [InlineData("2026 Kent State HS Meet #1")]
    [InlineData("2025 OATCCC D2 Indoor State Meet")]
    [InlineData("2021 Youngstown State Open/High School Meet #4")]
    public void OnlyTheOutdoorStateMeet_IsState(string meet) => Build(Wrap(), places: [Place(1, meet)]).Lede.Should().NotContain("State");

    [Fact]
    public void AnOldSeason_SaysItsNumbersAreAMinimum()
    {
        var page = Build(Wrap(w => { w.IsPartialData = true; w.SchoolRecordsSet = 0; w.TopTenMarks = 1; }));

        page.Lede.Should().Be("One mark is still in the all-time top 10.");
        page.Note.Should().Be("Only some results from this season are on file, mostly the ones that scored.");
        page.Counts.Select(c => $"{c.Number} {c.Label}").Should().Equal("50 marks", "81 athletes", "2 meets");
    }

    [Fact]
    public void MidSeason_ItSaysHowFar()
    {
        var page = Build(Wrap(), today: new DateTime(2026, 5, 7), more: new MeetListItemViewModel { Name = "C", Date = new DateTime(2026, 5, 20) });

        page.Note.Should().Be("The season so far, through May 5.");
        page.MeetsText.Should().Be("This season’s meets");
        page.MeetsDetail.Should().Be("Results so far, and what is coming up");
        Build(Wrap()).MeetsText.Should().Be("Both meets");
    }

    [Fact]
    public void Records_SplitIntoIndividualAndRelay()
    {
        WrapSchoolRecord Record(string name, bool relay, int broken, bool still, params string[] who) => new()
        {
            EventName = name, EventKey = "BOYS_X", IsRelay = relay, Gender = Gender.Male, Environment = Environment.Indoor, Mark = "5-08.00", TimesBroken = broken, StillRecord = still,
            Holders = who.Select(w => new WrapPerson { Name = w, Slug = w.ToLowerInvariant().Replace(' ', '-') }).ToList()
        };
        var page = Build(Wrap(w => w.SchoolRecords = [Record("High Jump", false, 2, true, "Grady Pamer"), Record("4x200M Relay", true, 1, false, "A Neill", "B Pamer"), Record("4x400M Relay", true, 1, true)]));

        page.RecordsNote.Should().Be("One individual, two relays.");
        page.IndividualRecords.Select(r => (r.Name, r.Detail, r.Mark, r.Href)).Should().Equal(("Grady Pamer", "Boys indoor high jump, broken twice", "5-08.00", "/roster/grady-pamer"));
        page.RelayRecords.Select(r => (r.Name, r.Detail, r.Href)).Should().Equal(
            ("Neill, Pamer", "Boys indoor 4x200M relay, since broken", "/events/boys_x"), ("Names not on file", "Boys indoor 4x400M relay", "/events/boys_x"));
    }

    [Fact]
    public void Jumps_ReadLikeAClock_OrATape()
    {
        WrapImprovement Jump(bool field, double difference) => new() { Athlete = new() { Name = "A B", Slug = "a-b" }, EventName = "Shot Put", Gender = Gender.Female, Environment = Environment.Outdoor, IsField = field, Difference = difference, Before = "8-00.00", After = "11-06.00" };
        var page = Build(Wrap(w => w.Improvements = [Jump(true, 42), Jump(true, 6.5), Jump(false, 62.69)]));

        page.Jumps[0].Detail.Should().Be("Girls shot put, 8-00.00 to 11-06.00");
        page.Jumps.Select(j => j.Achievement).Should().Equal("+3-06.00", "+0-06.50", "1:02.69 faster");
    }

    [Fact]
    public void Points_MixBothTeams_HighestFirst()
    {
        WrapScoringLeader L(string name, decimal points) => new() { Athlete = new() { Name = name, Slug = name }, Points = points };
        var page = Build(Wrap(w => { w.BoysLeaders = [L("b1", 172), L("b2", 142), L("b3", 9), L("b4", 8)]; w.GirlsLeaders = [L("g1", 173), L("g2", 124.17m)]; }));

        page.Points.Select(p => $"{p.Name} {p.Detail} {p.Mark}").Should().Equal("g1 Girls 173", "b1 Boys 172", "b2 Boys 142", "g2 Girls 124.17", "b3 Boys 9");
    }

    [Fact]
    public void Duals_AreCounted_AndSpelledOut()
    {
        var page = Build(Wrap(w => w.DualRecord = new WrapDualRecord
        {
            Girls = new() { Wins = 2 }, Boys = new() { Wins = 0, Losses = 1, Ties = 1 },
            Duals = [new() { Date = new DateTime(2026, 4, 8), Opponent = "Ravenna", MeetSlug = "x", Girls = "W 112-16", Boys = "L 27.5-109.5" }, new() { Date = new DateTime(2026, 4, 9), MeetName = "2026 Woodridge Dual", MeetSlug = "y", Boys = "T 70-70" }]
        }));

        page.DualsNote.Should().Be("Girls won all 2. Boys won none and tied 1 of 2.");
        page.Duals.Should().Equal(new SeasonDualViewModel("/meets/x", "Ravenna", "April 8", "Won 112–16", "Lost 27.5–109.5"), new SeasonDualViewModel("/meets/y", "Woodridge Dual", "April 9", null, "Tied 70–70"));
    }

    [Fact]
    public void WithoutResults_ItSaysSo_AndKeepsTheNeighbours()
    {
        var page = SeasonWrapPageBuilder.Build(new SeasonWrapViewModel { Name = "1997-1998", EndDate = new DateTime(1998, 6, 30), PreviousSeasonName = "1995-1996" }, null, [], [], Winter);

        page.Lede.Should().Be("No results from this season are on file.");
        page.Previous.Should().Be(new SeasonLinkViewModel("/seasons/1995-1996/wrap", "1995–96"));
    }
}
