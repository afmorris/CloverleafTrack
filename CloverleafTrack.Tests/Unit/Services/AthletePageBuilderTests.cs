using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Athletes;
using CloverleafTrack.ViewModels.Shared;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class AthletePageBuilderTests
{
    private static readonly DateTime Day1 = new(2026, 4, 10);

    private static IndividualPerformanceViewModel Perf(double? raw, string text, DateTime date, string meet = "2026 Bay Rocket Invitational", string? relay = null) =>
        new() { RawValue = raw, Performance = text, Date = date, MeetName = meet, RelayAthletes = relay, ResultStatus = raw.HasValue ? ResultStatus.Mark : ResultStatus.Disqualified };

    private static EventPerformanceGroupViewModel Group(int id, string name, bool field, params IndividualPerformanceViewModel[] perfs) =>
        new() { EventId = id, EventName = name, EventKey = $"key{id}", IsFieldEvent = field, IsRelay = name.Contains("Relay") || name.Contains("Medley"), EventSortOrder = id, Environment = Environment.Outdoor, Performances = [.. perfs] };

    private static PersonalRecordViewModel Record(int id, string name, string mark, int? rank = null, byte? percentile = null, string? relay = null, Environment environment = Environment.Outdoor) =>
        new() { EventId = id, EventName = name, EventKey = $"key{id}", Performance = mark, AllTimeRank = rank, IsSchoolRecord = rank == 1, Percentile = percentile, RelayAthletes = relay, Environment = environment, Date = Day1, MeetName = "2026 Bay Rocket Invitational" };

    private static AthleteDetailsViewModel Athlete(params EventPerformanceGroupViewModel[] groups) => new()
    {
        FirstName = "Adam", LastName = "Gray", GraduationYear = 2027, Class = "Junior",
        Seasons = groups.Length == 0 ? [] : [new SeasonPerformanceViewModel { SeasonName = "2025-2026", EventGroups = [.. groups] }]
    };

    [Fact]
    public void Build_NoResults_StillHasALede()
    {
        var page = AthletePageBuilder.Build(Athlete());

        page.Events.Should().BeEmpty();
        page.SeasonMeets.Should().BeEmpty();
        page.Lede.Should().Be("Junior, class of 2027.");
    }

    [Theory]
    [InlineData("2020-2021", null, "personal records")]
    [InlineData("2020-2021", "2019-2020", "personal records since 2020–21")]
    [InlineData("1992-1993", null, "mark on file")]
    public void Hero_CountsPersonalRecords_OnlyWhereEveryResultIsOnFile(string season, string? before, string label)
    {
        var athlete = Athlete(Group(1, "100M", false, Perf(12.8, "12.80", Day1)));
        athlete.Seasons[0].SeasonName = season;
        if (before != null) athlete.Seasons.Add(new SeasonPerformanceViewModel { SeasonName = before });

        AthletePageBuilder.Build(athlete).Hero.Last().Label.Should().Be(label);
    }

    [Fact]
    public void Events_MostMeetsFirst_RelaysIncluded()
    {
        var page = AthletePageBuilder.Build(Athlete(
            Group(1, "100M", false, Perf(12.8, "12.80", Day1)),
            Group(2, "4x100M Relay", false, Perf(47, "47.00", Day1, relay: "Adam Gray|~|Josh Powers"), Perf(46.4, "46.40", Day1.AddDays(3), "2026 Metro", "Adam Gray|~|Josh Powers"))));

        page.Events.Select(e => e.Label).Should().Equal("4x100M", "100M");
        page.Events[0].WideChart.Should().NotBeNull();
        page.Events[1].WideChart.Should().BeNull("one dot shows nothing");
        page.Events[0].Results[0].Teammates.Should().ContainSingle().Which.Slug.Should().Be("josh-powers");
    }

    [Fact]
    public void Results_OnePerMeet_KeepsTheBetterMark_AndMarksTheCareerBestOnce()
    {
        var page = AthletePageBuilder.Build(Athlete(Group(1, "100M", false,
            Perf(13.2, "13.20", Day1), Perf(12.8, "12.80", Day1), Perf(12.8, "12.80", Day1.AddDays(7), "2026 Metro"))));

        var results = page.Events.Single().Results;
        results.Select(r => r.Mark).Should().Equal("12.80", "12.80");
        results.Select(r => r.IsBest).Should().Equal(false, true);
        results[0].MeetName.Should().Be("Metro");
        results[0].MeetSlug.Should().Be("2026-metro", "links need the full name");
    }

    [Fact]
    public void NoMarkResult_IsListed_ButNotCharted()
    {
        var ev = AthletePageBuilder.Build(Athlete(Group(1, "100M", false,
            Perf(12.8, "12.80", Day1), Perf(null, "DQ", Day1.AddDays(7), "2026 Metro")))).Events.Single();

        ev.Results.Should().HaveCount(2);
        ev.Results[0].NoMarkReason.Should().Be("Disqualified");
        ev.WideChart.Should().BeNull();
    }

    [Fact]
    public void AttemptWithoutAMark_IsUnrecorded_NotAFoul()
    {
        var perf = Perf(1512, "126-00.00", Day1);
        perf.AttemptSeries = new PerformanceAttemptSeriesViewModel
        {
            Attempts = [new() { IsPass = true }, new() { IsFoul = true }, new() { DistanceInches = 1512, IsBest = true }]
        };
        var page = AthletePageBuilder.Build(Athlete(Group(1, "Discus", true, perf)));

        var series = page.SeasonMeets.Single().Marks.Single().Series;
        series.Select(s => s.Text).Should().Equal("–", "Foul", "126-00.00");
        series.Select(s => s.IsUnrecorded).Should().Equal(true, false, false);
        page.SeasonHasUnrecordedAttempts.Should().BeTrue();
    }

    [Fact]
    public void Hero_SchoolRecordsLead_ThenTheEventsDoneMost_RelaysEqual()
    {
        var details = Athlete(
            Group(1, "100M", false, Perf(12.8, "12.80", Day1)),
            Group(2, "4x100M Relay", false, Perf(47, "47.00", Day1), Perf(46.4, "46.40", Day1.AddDays(3), "2026 Metro")),
            Group(3, "Discus", true, Perf(1512, "126-00.00", Day1)));
        details.PersonalRecords = [Record(1, "100M", "12.80", percentile: 40), Record(2, "4x100M Relay", "46.40", relay: "Adam Gray|~|Josh Powers"), Record(3, "Discus", "126-00.00", rank: 1)];

        var page = AthletePageBuilder.Build(details);

        page.Hero.Select(h => h.Label).Should().Equal("discus, school record", "4x100M relay", "100M", "personal records");
        page.Lede.Should().Be("Junior, class of 2027. Holds the school record in the discus.");
    }

    [Fact]
    public void Bests_RunnerAndThrower_GetsAListForEach()
    {
        var details = Athlete();
        details.PersonalRecords = [Record(1, "100M", "12.80"), Record(3, "Discus", "126-00.00", percentile: 83), Record(4, "3-Person Discus Relay", "316-09.00", relay: "Jacob Atkinson|~|Adam Gray|~|Ethan Martin")];

        var bests = AthletePageBuilder.Build(details).Bests;

        bests.Select(b => b.Title).Should().BeEquivalentTo("Throwing", "Running");
        var throwing = bests.Single(b => b.Title == "Throwing").Rows;
        throwing.Single(r => r.Name == "Discus").Note.Should().Be("Top 17%");
        throwing.Single(r => r.Name == "3-person discus relay").Detail.Should().Be("With Atkinson and Martin");
    }

    [Fact]
    public void Bests_RelayStanding_IsShownLikeAnyOtherEvent()
    {
        var details = Athlete();
        details.PersonalRecords = [Record(1, "4x100M Weight Relay", "52.89", percentile: 78, relay: "Adam Gray|~|Josh Powers")];

        var row = AthletePageBuilder.Build(details).Bests.Single().Rows.Single();

        row.Note.Should().Be("Top 22%");
        row.NoteIsAchievement.Should().BeTrue();
        row.Detail.Should().Be("With Powers, April 10, 2026", "the standing takes the date's place on the right");
    }

    [Fact]
    public void Bests_OnlyRunning_SplitsIndividualAndRelays_AndSaysIndoor()
    {
        var details = Athlete();
        details.PersonalRecords = [Record(1, "1600M", "4:49.48", rank: 2, environment: Environment.Indoor), Record(2, "800M Sprint Medley", "1:45.03", relay: "Adam Gray|~|Grady Pamer|~|Ethan Gray|~|Bryce Neill")];

        var bests = AthletePageBuilder.Build(details).Bests;

        bests.Select(b => b.Title).Should().Equal("Personal bests", "Relays");
        bests[0].Rows.Single().Name.Should().Be("1600M, indoor");
        bests[0].Rows.Single().Note.Should().Be("2nd all-time");
        bests[1].Rows.Single().Name.Should().Be("800M sprint medley relay");
        bests[1].Rows.Single().Detail.Should().Be("With Pamer, E. Gray and Neill");
    }

    [Fact]
    public void Chart_FasterIsLower_FartherIsHigher()
    {
        List<ProgressMark> marks = [new("x", 12, "a", "Junior"), new("x", 13, "b", "Junior")];

        var time = ProgressChartBuilder.Build(marks, isField: false, null, 884, 154);
        var field = ProgressChartBuilder.Build(marks, isField: true, null, 884, 154);

        time.Points[0].Y.Should().BeGreaterThan(time.Points[1].Y, "a faster time sits lower on the page");
        time.Points[0].IsBest.Should().BeTrue();
        field.Points[1].Y.Should().BeLessThan(field.Points[0].Y);
        field.Points[1].IsBest.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Chart_StaysInsideItsBox_WhateverTheRange(bool field)
    {
        foreach (var (a, b) in new[] { (12.80, 12.81), (12.8, 12.8), (46.4, 49.98), (600.0, 905.5), (24.0, 1800.0) })
        {
            List<ProgressMark> marks = [new("x", a, "a", "Freshman"), new("x", b, "b", "Sophomore")];
            var chart = ProgressChartBuilder.Build(marks, field, (a + b) / 2, 326, 162);

            chart.Points.Should().OnlyContain(p => p.X >= 60 && p.X <= 304 && p.Y >= 24 && p.Y <= 130);
            chart.Ticks.Should().HaveCountLessThanOrEqualTo(4).And.OnlyContain(t => t.Position >= 23.9 && t.Position <= 130.1);
        }
    }

    [Fact]
    public void UnknownMeet_ShowsOnlyTheYear_InTheTable_TheChartAndMeetByMeet()
    {
        var page = AthletePageBuilder.Build(Athlete(Group(1, "3200M", false,
            Perf(572.6, "9:32.60", new DateTime(1986, 5, 1), "1986 Unknown Meet"), Perf(580, "9:40.00", Day1))));

        var result = page.Events.Single().Results.Single(r => r.Mark == "9:32.60");
        result.When.Should().Be("1986");
        result.MeetName.Should().BeNull();
        page.Events[0].WideChart!.Points.Select(p => p.Label).Should().Equal("9:32.60, 1986", "9:40.00, Apr 10, 2026");
        page.SeasonMeets.Select(m => (m.Name, m.When)).Should().Equal(("Bay Rocket Invitational", "April 10"), ("Meet not on file", "1986"));
    }

    [Fact]
    public void Chart_CrowdedYears_ShortenToAbbreviations()
    {
        var marks = new[] { "Freshman", "Sophomore", "Junior", "Senior" }
            .Select((y, i) => new ProgressMark("x", 12 + i, "x", y)).ToList();

        ProgressChartBuilder.Build(marks, false, null, 200, 162).Years.Select(y => y.Label).Should().Equal("Fr", "So", "Jr", "Sr");
        ProgressChartBuilder.Build(marks, false, null, 884, 154).Years.Select(y => y.Label).Should().Equal("Freshman", "Sophomore", "Junior", "Senior");
    }

    [Fact]
    public void EstimatedClassYear_IsMarked_AndNeverGivesAGrade()
    {
        var athlete = Athlete(Group(1, "Mile", false, Perf(289, "4:49.0", new DateTime(1974, 4, 15)), Perf(292.6, "4:52.6", new DateTime(1974, 5, 14))));
        (athlete.GraduationYear, athlete.GraduationYearIsEstimate, athlete.Class) = (1974, true, "1974 Graduate");
        athlete.PersonalRecords = [Record(1, "Mile", "4:49.0")];

        athlete.ClassOf.Should().Be("Class of 1974 (estimated)");
        AthletePageBuilder.Build(athlete).Lede.Should().Be("Class of 1974 (estimated). Competed in the mile.");
        var wrap = AthleteWrapCalculator.Build(athlete, "adam-gray");
        wrap.SeasonRows.Should().OnlyContain(r => r.Class == null);
    }

    [Fact]
    public void PlacesOnly_StillListsTheResults()
    {
        var second = Perf(null, "2nd", new DateTime(1974, 4, 23), "1974 Triway Dual");
        second.ResultStatus = ResultStatus.NotOnFile;
        var athlete = Athlete(Group(1, "High Jump", true, second));
        (athlete.GraduationYear, athlete.GraduationYearIsEstimate, athlete.Class, athlete.Seasons[0].SeasonName) = (1974, true, "1974 Graduate", "1973-1974");
        var page = AthletePageBuilder.Build(athlete);

        page.Lede.Should().Be("Class of 1974 (estimated). Competed in the high jump.");
        page.Hero.Single().Should().BeEquivalentTo(new { Value = "1", Label = "result on file" });
        page.Events.Single().Results.Single().Should().BeEquivalentTo(new { Mark = "2nd", NoMarkReason = "Height not on file", IsPlaceOnly = true });
    }
}
