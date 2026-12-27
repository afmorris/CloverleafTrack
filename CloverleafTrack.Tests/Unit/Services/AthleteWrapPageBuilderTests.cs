using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Athletes;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class AthleteWrapPageBuilderTests
{
    private static IndividualPerformanceViewModel P(string mark, double raw, string date, bool pr = false, string? relay = null, bool sr = false, bool was = false, bool broke = false) => new()
    {
        Performance = mark, RawValue = raw, Date = DateTime.Parse(date), MeetName = $"Meet {date}", IsPersonalBest = pr, RelayAthletes = relay, IsSchoolRecord = sr, WasSchoolRecord = was, BrokeRecord = broke
    };

    private static EventPerformanceGroupViewModel G(int id, string name, bool field, params IndividualPerformanceViewModel[] perfs) =>
        new() { EventId = id, EventName = name, EventKey = $"KEY{id}", IsFieldEvent = field, Environment = Environment.Outdoor, Performances = [.. perfs] };

    private static SeasonPerformanceViewModel Season(string name, params EventPerformanceGroupViewModel[] groups) => new() { SeasonName = name, EventGroups = [.. groups] };

    private static PersonalRecordViewModel Record(int id, string name, string mark, int? rank = null, string? relay = null) => new()
    {
        EventId = id, EventName = name, EventKey = $"KEY{id}", Performance = mark, AllTimeRank = rank, IsSchoolRecord = rank == 1, RelayAthletes = relay, Environment = Environment.Outdoor, Date = new DateTime(2026, 5, 1), MeetName = "2026 Metro"
    };

    private const string Winter = "2026 Graduate", Spring = "Senior";

    /// <summary>Newest season first, as the athlete service returns them.</summary>
    private static AthleteWrapPageViewModel Build(string cls, List<PersonalRecordViewModel> records, params SeasonPerformanceViewModel[] seasons) =>
        AthleteWrapPageBuilder.Build(new AthleteDetailsViewModel
        {
            FirstName = "Sam", LastName = "Stride", GraduationYear = 2026, Gender = Gender.Female, Class = cls, PersonalRecords = records, Seasons = [.. seasons],
            TotalSchoolRecords = records.Count(r => r.IsSchoolRecord),
            TotalPRs = seasons.SelectMany(s => s.EventGroups).SelectMany(g => g.Performances).Count(p => p.IsPersonalBest && !p.IsRelay && p.Date.Year > 2020)
        }, "sam-stride");

    private static SeasonPerformanceViewModel[] TwoSeasons =>
    [
        Season("2025-2026", G(1, "400M", false, P("57.00", 57, "2026-05-01", pr: true, sr: true)), G(3, "4x400M Relay", false, P("4:00.00", 240, "2026-05-01", pr: true, relay: "Sam Stride|~|Al Fast", sr: true))),
        Season("2024-2025", G(1, "400M", false, P("60.00", 60, "2025-04-01", pr: true), P("59.00", 59, "2025-04-08", pr: true, was: true, broke: true)))
    ];

    [Fact]
    public void TheSummary_NamesRecords_TheBiggestGain_AndPersonalRecords()
    {
        var records = new List<PersonalRecordViewModel> { Record(1, "400M", "57.00", 1), Record(3, "4x400M Relay", "4:00.00", 1, "Sam Stride|~|Al Fast") };

        Build(Winter, records, TwoSeasons).Lede.Should().Be("Two school records, 3.00 seconds taken off the 400M, and three personal records in two seasons.");
        Build(Spring, records, TwoSeasons).Lede.Should().EndWith("in two seasons so far.");
    }

    [Fact]
    public void Counts_And_SeasonRows_AddUp()
    {
        var page = Build(Winter, [Record(1, "400M", "57.00", 1)], TwoSeasons);

        page.When.Should().Be("Class of 2026, 2024–25 to 2025–26.");
        page.Counts.Select(c => $"{c.Number} {c.Label}").Should().Equal("2 seasons", "3 meets", "3 personal records", "1 school record held");
        page.Seasons.Select(s => (s.Name, s.Detail, s.Mark, s.Achievement)).Should().Equal(
            ("2024–25", "Junior, 2 meets, 1 event", "2 PRs", "1 school record set, since broken"),
            ("2025–26", "Senior, 1 meet, 2 events", "1 PR", "2 school records set"));
        page.Improvements.Select(i => (i.Name, i.Detail, i.Achievement, i.Href)).Should().Equal(("400M", "60.00 to 57.00", "3.00 seconds faster", "/events/key1"));
    }

    [Fact]
    public void FieldGains_AreLengths()
    {
        var page = Build(Winter, [Record(1, "Long Jump", "18-00.00", 4)], Season("2025-2026", G(1, "Long Jump", true, P("15-00.00", 180, "2026-04-01", pr: true), P("18-00.00", 216, "2026-05-01", pr: true))));

        page.Lede.Should().Be("A mark in the all-time top 10, 3-00.00 added in the long jump, and two personal records in one season.");
        page.Improvements.Single().Achievement.Should().Be("+3-00.00");
        page.Bests.Single().Rows.Single().Achievement.Should().Be("4th all-time");
    }

    [Fact]
    public void AnOldCareer_CountsMarks_NotPersonalRecords()
    {
        var page = Build(Winter, [], Season("1988-1989", G(1, "400M", false, P("60.00", 60, "1989-04-01", pr: true))));

        page.Lede.Should().Be("One mark on file in one season.");
        page.Counts.Select(c => c.Label).Should().Equal("season", "meet", "mark");
        page.Note.Should().StartWith("Only some results from this season");
        page.Seasons.Single().Mark.Should().BeEmpty();
    }

    [Fact]
    public void Bests_StopAtFive_AndKeepARelaysDate()
    {
        var records = Enumerable.Range(1, 7).Select(i => Record(i, $"{i}00M", "60.00")).Append(Record(9, "4x400M Relay", "4:00.00", null, "Sam Stride|~|Al Fast")).ToList();
        var page = Build(Winter, records, Season("2025-2026", G(1, "100M", false, P("60.00", 60, "2026-04-01"))));

        page.Bests.Select(b => b.Rows.Count).Should().Equal(5, 1);
        page.Bests[1].Rows[0].Detail.Should().Be("With Fast, May 1, 2026");
        page.Bests[1].Rows[0].Achievement.Should().BeNull();
    }

    [Fact]
    public void ACareerAcross2020_CountsPersonalRecordsFromThen()
    {
        var page = Build(Winter, [],
            Season("2020-2021", G(1, "400M", false, P("57.00", 57, "2021-05-01", pr: true))),
            Season("2019-2020", G(1, "400M", false, P("60.00", 60, "2020-02-01", pr: true))));

        page.Counts.Select(c => $"{c.Number} {c.Label}").Should().Equal("2 seasons", "2 meets", "1 personal record");
        page.Seasons.Select(s => s.Mark).Should().Equal("", "1 PR");
        page.Note.Should().EndWith("so personal records are counted from then on.");
    }

    [Fact]
    public void Bests_NeverHideASchoolRecord()
    {
        var records = Enumerable.Range(1, 7).Select(i => Record(i, $"{i}x400M Relay", "4:00.00", i < 7 ? 1 : 11, "Sam Stride|~|Al Fast")).ToList();
        var page = Build(Winter, records, Season("2025-2026", G(1, "1x400M Relay", false, P("4:00.00", 240, "2026-04-01", relay: "Sam Stride|~|Al Fast"))));

        page.Bests.Single().Rows.Select(r => r.Achievement).Should().HaveCount(6).And.AllBe("School record");
    }

    [Fact]
    public void Bests_NeverHideATopTenMark()
    {
        var records = Enumerable.Range(1, 9).Select(i => Record(i, $"{i}00M", "60.00", i <= 7 ? 2 : 11)).ToList();

        Build(Winter, records, Season("2025-2026", G(1, "100M", false, P("60.00", 60, "2026-04-01")))).Bests.Single().Rows.Should().HaveCount(7);
    }

    [Fact]
    public void AGainInsideOneSeason_IsNotSpreadOverTheCareer()
    {
        var gain = Season("2025-2026", G(1, "Discus", true, P("50-00.00", 600, "2026-04-01", pr: true), P("74-08.00", 896, "2026-05-20", pr: true)));
        var other = Season("2024-2025", G(2, "Shot Put", true, P("20-00.00", 240, "2025-04-01")));

        Build(Winter, [], gain, other).Lede.Should().StartWith("24-08.00 added in the discus in one season");
    }

    [Fact]
    public void AFirstMarkOnFile_IsARecordSet_OnlyWhileItStands()
    {
        var page = Build(Winter, [], Season("1987-1988", G(1, "100M", false, P("14.50", 14.5, "1988-04-01", was: true)), G(2, "200M", false, P("30.30", 30.3, "1988-04-01", sr: true))));

        page.Seasons.Single().Achievement.Should().Be("1 school record set");
    }

    [Fact]
    public void Improvements_CompareMeets_NotRounds_NorMadeUpDates()
    {
        var sameDay = G(1, "400M", false, P("60.00", 60, "2026-04-01"), P("57.00", 57, "2026-04-01"));
        var unknown = G(2, "100M", false, P("12.50", 12.5, "2026-04-02"), P("12.00", 12, "2026-06-01"));
        unknown.Performances[0].MeetName = "2026 Unknown Meet";

        Build(Winter, [], Season("2025-2026", sameDay, unknown)).Improvements.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true, "No results yet.")]
    [InlineData(false, "No results on file.")]
    public void WithoutResults_ItSaysSo(bool onTeam, string lede) => Build(onTeam ? Spring : Winter, []).Lede.Should().Be(lede);
}
