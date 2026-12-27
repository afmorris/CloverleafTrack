using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Admin.DataQuality;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.Services;

public class DataQualityReportBuilderTests
{
    private readonly DataQualityDto data = new();

    private int Add(string ev, double? seconds = null, double? inches = null, string date = "2026-05-01", int meet = 1, Gender gender = Gender.Female, double? final = null, params (int Id, string Name, Gender Gender, int Class)[] who)
    {
        var id = data.Marks.Count + 1;
        data.Marks.Add(new QualityMarkDto
        {
            PerformanceId = id, MeetId = meet, MeetName = "2026 Test Dual", MeetDate = DateTime.Parse(date), EventId = ev.GetHashCode(), EventName = ev, EventGender = gender,
            Environment = Environment.Outdoor, IsRelay = who.Length != 1, TimeSeconds = seconds, DistanceInches = inches, FinalSeconds = final
        });
        data.People.AddRange(who.Select(w => new QualityPersonDto { PerformanceId = id, AthleteId = w.Id, Name = w.Name, Gender = w.Gender, GraduationYear = w.Class }));
        return id;
    }

    private List<DataQualityFindingViewModel> Findings(string title) => DataQualityReportBuilder.Build(data, []).Checks.Single(c => c.Title == title).Findings;

    private static readonly (int, string, Gender, int) Ann = (1, "Ann Lee", Gender.Female, 2026), Bea = (2, "Bea Fox", Gender.Female, 2026), Cal = (3, "Cal Ray", Gender.Male, 2026);

    [Fact]
    public void ClassYear_RunsThroughJune30_AndAnAthleteIsListedOnce()
    {
        Add("100M", 13, date: "2026-06-30", who: Bea);
        Add("100M", 13, date: "2026-07-01", who: Ann);
        Add("200M", 27, date: "2027-04-10", who: Ann);

        var finding = Findings("Results after the class year").Should().ContainSingle().Subject;
        finding.What.Should().Be("Ann Lee, class of 2026");
        finding.Detail.Should().StartWith("2 results after graduating");
        finding.Href.Should().Be("/Admin/Athletes/Edit/1");
    }

    [Fact]
    public void OddRelays_AreListed_ButNotTheFunRelays_NorAnEventWithFewMarks()
    {
        for (var i = 0; i < 10; i++) { Add("4x400M Relay", 250 + i); Add("4x100M Relay", 52 + i * 0.1); }
        Add("4x400M Relay", 480);
        var odd = Add("4x100M Relay", 70);
        Add("4x800M Relay", 600);
        Add("4x800M Relay", 1200);

        Findings("Relay marks far from the usual").Should().ContainSingle().Which.Href.Should().Be($"/Admin/Performances/Edit/{odd}");
    }

    [Fact]
    public void WrongGender_CoversRelayLegs_AndLeavesMixedRelaysAlone()
    {
        Add("4x200M Relay", 115, who: [Ann, Cal]);
        Add("4x400M Relay", 250, gender: Gender.Mixed, who: [Ann, Cal]);

        Findings("Girls and boys mixed up").Should().ContainSingle().Which.Detail.Should().StartWith("Cal Ray at 2026 Test Dual");
    }

    [Fact]
    public void Duplicates_MatchTheTeamInAnyOrder_AtOneMeet()
    {
        Add("4x200M Relay", 115, who: [Ann, Bea]);
        Add("4x200M Relay", 117, who: [Bea, Ann]);
        Add("4x200M Relay", 116, meet: 2, who: [Ann, Bea]);

        Findings("Same result twice").Should().ContainSingle().Which.Detail.Should().StartWith("On file as 1:55.00 and 1:57.00");
    }

    [Fact]
    public void WrongPlaces_CompareTheSameOpponent()
    {
        var ann = Add("Discus", inches: 1461, who: Ann);
        var bea = Add("Discus", inches: 1393, who: Bea);
        data.Places.AddRange([new() { PerformanceId = ann, Place = 3, School = "Norton" }, new() { PerformanceId = bea, Place = 1, School = "Norton" }, new() { PerformanceId = bea, Place = 5, School = "Field" }]);

        var finding = Findings("Places that contradict the marks").Should().ContainSingle().Subject;
        finding.What.Should().Contain("Ann Lee").And.Contain("121-09.00");
        finding.Detail.Should().StartWith("3rd against Norton, behind Bea Fox in 1st with 116-01.00");
    }

    [Fact]
    public void WrongPlaces_UseTheFinal_NotAFasterPrelim()
    {
        var ann = Add("100M", 12.5, final: 13.1, who: Ann);
        var bea = Add("100M", 12.7, final: 12.9, who: Bea);
        data.Places.AddRange([new() { PerformanceId = ann, Place = 2 }, new() { PerformanceId = bea, Place = 1 }]);

        Findings("Places that contradict the marks").Should().BeEmpty();
    }
}
