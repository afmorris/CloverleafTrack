using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Leaderboard;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class EventPageBuilderTests
{
    private static LeaderboardPerformanceDto Mark(int athlete, double value, string date, string meet = "2026 Metro Championships", string name = "3200M", bool field = false,
        int graduates = 2026, bool active = false, Gender gender = Gender.Male, Environment environment = Environment.Outdoor) => new()
    {
        PerformanceId = athlete * 10000 + (int)value, AthleteId = athlete, AthleteFirstName = $"First{athlete}", AthleteLastName = $"Last{athlete}",
        EventName = name, EventKey = "KEY", Gender = gender, Environment = environment, GraduationYear = graduates, IsActive = active,
        TimeSeconds = field ? null : value, DistanceInches = field ? value : null, MeetName = meet, MeetDate = DateTime.Parse(date), MeetId = 1, SeasonId = DateTime.Parse(date).Year, SeasonName = "S"
    };

    private static LeaderboardPerformanceDto Relay(int id, double value, string date, string name, bool field = false, int meetId = 1)
    {
        var m = Mark(0, value, date, name: name, field: field);
        m.PerformanceId = id; m.AthleteId = null; m.GraduationYear = null; m.MeetId = meetId;
        return m;
    }

    private static RelayMemberDto Member(int relay, int athlete, string last, int graduates = 2026, bool active = false) =>
        new() { PerformanceId = relay, AthleteId = athlete, FirstName = $"F{athlete}", LastName = last, GraduationYear = graduates, IsActive = active };

    private static IndividualMarkDto Own(int athlete, string name, double value, bool field = false, int meetId = 1, byte? percentile = null, int? rank = null) =>
        new() { AthleteId = athlete, EventName = name, Environment = Environment.Outdoor, MeetId = meetId, TimeSeconds = field ? null : value, DistanceInches = field ? value : null, Percentile = percentile, AllTimeRank = rank };

    private static EventPageViewModel Build(params LeaderboardPerformanceDto[] marks) =>
        EventPageBuilder.Build(new EventPageData([.. marks]) { CurrentSeasonYear = 2027, CurrentSeasonId = 2027 });

    [Theory]
    [InlineData("3200M", Gender.Male, Environment.Outdoor, "Boys 3200M")]
    [InlineData("60M Hurdles", Gender.Female, Environment.Indoor, "Girls indoor 60M hurdles")]
    [InlineData("Shot Put", Gender.Male, Environment.Outdoor, "Boys shot put")]
    [InlineData("800M Sprint Medley", Gender.Female, Environment.Outdoor, "Girls 800M sprint medley relay")]
    [InlineData("2-Person Triple Jump Relay", Gender.Male, Environment.Outdoor, "Boys 2-person triple jump relay")]
    [InlineData("Swedish Relay", Gender.Male, Environment.Outdoor, "Boys Swedish relay")]
    [InlineData("Mixed 4x400M Relay", Gender.Mixed, Environment.Outdoor, "Mixed 4x400M relay")]
    public void Title_ReadsAsAPhrase(string name, Gender gender, Environment environment, string expected) =>
        Build(Mark(1, 10, "2026-05-01", name: name, gender: gender, environment: environment)).Title.Should().Be(expected);

    [Fact]
    public void Record_AndTheOneBefore_WithAnUnknownMeetShownAsJustTheYear()
    {
        var page = Build(Mark(1, 569.91, "2026-05-23"), Mark(2, 572.60, "1986-05-01", "1986 Unknown Meet"), Mark(3, 575.7, "2002-06-07"));

        page.Record.Mark.Should().Be("9:29.91");
        page.Record.When.Should().Be("May 23, 2026, Metro Championships");
        page.Previous!.Mark.Should().Be("9:32.60");
        page.Previous.When.Should().Be("1986");
        page.Previous.Note.Should().Be("The first record on file");
        page.Lede.Should().Be("First1 Last1 holds the record. The one before it stood for 40 years.");
        page.History.Should().BeNull("the two cards already say it");
    }

    [Fact]
    public void Lede_WhenTheHolderBeatTheirOwnRecord_CountsIt() =>
        Build(Mark(1, 560, "2026-05-23"), Mark(1, 570, "2025-05-23"), Mark(2, 580, "2001-05-01")).Lede.Should().Be("First1 Last1 holds the record, and has set it twice.");

    [Fact]
    public void History_FasterGapsReadLikeAClock_AndAnEqualledRecordIsNotANewOne()
    {
        var page = Build(Mark(1, 500, "2026-05-01"), Mark(2, 565.5, "2010-05-01"), Mark(4, 565.5, "2012-05-01"), Mark(3, 571.78, "2000-05-01"));

        page.History!.Note.Should().Be("Broken twice since 2000.");
        page.History.Rows.Select(r => r.Note).Should().Equal("1:05.50 faster", "6.28 seconds faster", "First on file");
    }

    [Theory]
    [InlineData("High Jump", "0-10.50 higher")]
    [InlineData("Discus", "0-10.50 farther")]
    public void History_FieldGapsReadLikeATape(string name, string expected) =>
        Build(Mark(3, 80.5, "2026-05-01", name: name, field: true), Mark(2, 70, "2025-05-01", name: name, field: true), Mark(1, 60, "2024-05-01", name: name, field: true))
            .History!.Rows[0].Note.Should().Be(expected);

    [Fact]
    public void Top_OneRowPerPerson_TiesShareAPlace_AndGraduatesStillFlaggedActiveAreNotOnTheTeam()
    {
        var marks = Enumerable.Range(1, 12).Select(i => Mark(i, 500 + (i == 3 ? 2 : i), "2026-05-01", graduates: i == 1 ? 2026 : 2027, active: true)).ToList();
        marks.Insert(1, Mark(1, 501.5, "2026-05-02"));
        var page = Build([.. marks]);

        page.Top.Title.Should().Be("Fastest ten");
        page.Top.Rows.Should().HaveCount(10);
        page.Top.Rows.Take(4).Select(r => r.Rank).Should().Equal(1, 2, 2, 4);
        page.Top.Rows.Take(2).Select(r => r.OnTeamNow).Should().Equal(false, true);
        page.Top.Rows[0].Detail.Should().Be("Senior, 2026");
        page.Top.Rows[1].Detail.Should().Be("Junior, 2026. 1.00 seconds back");
        page.All.Should().HaveCount(13);
        page.AllTitle.Should().Be("All 13 races on file");
    }

    [Fact]
    public void FewMarks_AreListedOnce_WithNoSecondTable()
    {
        var page = Build(Mark(1, 500, "2026-05-01"), Mark(1, 510, "2026-04-01"));

        page.Top.Title.Should().Be("Every mark on file");
        page.Top.Rows.Should().HaveCount(2);
        page.All.Should().BeEmpty();
    }

    [Fact]
    public void Relay_SameFourInAnotherOrder_IsTheSameTeam()
    {
        var marks = Enumerable.Range(1, 11).Select(i => Relay(i, 230 + i, $"2026-04-{i + 10}", "4x400M Relay")).ToList();
        var members = marks.SelectMany(m => m.PerformanceId <= 2
            ? new[] { 4, 3, 2, 1 }.Select(a => Member(m.PerformanceId, m.PerformanceId == 1 ? a : 5 - a, $"L{(m.PerformanceId == 1 ? a : 5 - a)}"))
            : [Member(m.PerformanceId, 100 + m.PerformanceId, "Solo")]).ToList();

        var page = EventPageBuilder.Build(new EventPageData(marks) { Members = members, CurrentSeasonYear = 2027 });

        page.Together!.Title.Should().Be("One spring together");
        page.Together.Rows.Should().HaveCount(2);
        page.Together.Note.Should().Be("Two races, from 3:52.00 to 3:51.00.");
        page.Top.Title.Should().Be("Fastest ten foursomes");
        page.Members.Select(m => m.Name).Should().Equal("F4 L4", "F3 L3", "F2 L2", "F1 L1");
    }

    [Fact]
    public void Relay_MemberCard_UsesTheirBestInTheLeg_ElseTheirStrongestEventOfThatKind()
    {
        var page = EventPageBuilder.Build(new EventPageData([Relay(1, 235.68, "2026-06-06", "4x400M Relay")])
        {
            Members = [Member(1, 1, "Porter", 2027, true), Member(1, 2, "Akers", 2029, true), Member(1, 3, "Shook")],
            MemberMarks = [Own(1, "400M", 62), Own(1, "400M", 63), Own(1, "100M", 12, percentile: 99), Own(2, "200M", 26.52, percentile: 90, rank: 3), Own(2, "Shot Put", 400, field: true, percentile: 95)],
            CurrentSeasonId = 2027, CurrentSeasonYear = 2027
        });

        page.MembersNote.Should().Be("Two of them are on the team now.");
        page.Members.Select(m => m.Status).Should().Equal("Back as a senior", "Back as a sophomore", "Class of 2026");
        page.Members.Select(m => m.Mark).Should().Equal("1:02.00", "26.52", null);
        page.Members[1].MarkLabel.Should().Be("200M best");
        page.Members[1].Rank.Should().Be("3rd all-time");
    }

    private static EventPageViewModel TripleJump(double secondLeg) => EventPageBuilder.Build(new EventPageData(
        [Relay(1, 818, "2026-03-28", "2-Person Triple Jump Relay", true, meetId: 7), Relay(2, 807.5, "2025-04-04", "2-Person Triple Jump Relay", true, meetId: 8)])
    {
        Members = [Member(1, 1, "Jordan"), Member(1, 2, "Sewalish"), Member(2, 1, "Jordan"), Member(2, 3, "Kovach")],
        MemberMarks =
        [
            Own(1, "Triple Jump", 423, true, 7), Own(2, "Triple Jump", secondLeg, true, 7), Own(1, "Triple Jump", 417.5, true, 8), Own(3, "Triple Jump", 390, true, 8),
            Own(2, "Long Jump", 999, true, 7)
        ],
        Records =
        [
            new() { PerformanceId = 5, EventName = "3-Person Triple Jump Relay", EventKey = "BOYS_3P", Gender = Gender.Male, DistanceInches = 1211.25, RelayName = "A Agnes|~|B Miglich|~|C Pistor", MeetDate = new DateTime(2011, 4, 1) },
            new() { PerformanceId = 6, EventName = "3-Person Long Jump Relay", EventKey = "OTHER", Gender = Gender.Male, DistanceInches = 700 },
            new() { PerformanceId = 0, EventName = "3-Person Triple Jump Relay", EventKey = "NEVER_RUN", Gender = Gender.Female }
        ],
        CurrentSeasonYear = 2027
    });

    [Fact]
    public void FieldRelay_ShowsHowTheMarksAddUp()
    {
        var page = TripleJump(395);

        page.AddsUpNote.Should().Be("Each jumper’s best that day, added together.");
        page.AddsUp.Should().HaveCount(2);
        page.AddsUp[0].Legs.Select(l => $"{l.Name} {l.Mark}").Should().Equal("Jordan 35-03.00", "Sewalish 32-11.00");
        page.AddsUp[1].Width.Should().BeApproximately(98.72, .01);
        page.Lede.Should().Be("0-10.50 farther than the record from 2025.");
        page.Record.HolderLine.Should().Be("F1 Jordan, F2 Sewalish");
        page.Related!.Rows.Should().ContainSingle().Which.Href.Should().Be("/events/boys_3p");
        page.Related.Rows[0].Name.Should().Be("Boys 3-person");
    }

    [Fact]
    public void FieldRelay_MarksThatDoNotAddUp_AreNotShown() => TripleJump(380).AddsUp.Should().BeEmpty();

    [Fact]
    public void Relay_WithNobodyOnFile_StillBuilds() =>
        Build(Relay(1, 235, "1988-05-01", "4x400M Relay")).Record.HolderLine.Should().Be("Names not on file");
}
