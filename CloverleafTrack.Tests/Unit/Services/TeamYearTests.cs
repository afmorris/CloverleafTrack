using CloverleafTrack.Models;
using CloverleafTrack.Services;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class TeamYearTests
{
    [Theory]
    [InlineData("2026-05-01", 2026, 2026)]  // in season
    [InlineData("2026-07-31", 2026, 2026)]  // the school year turns over on August 1
    [InlineData("2026-08-01", 2026, 2027)]
    [InlineData("2026-12-23", 2026, 2027)]  // next season not added yet
    [InlineData("2026-12-23", 2027, 2027)]
    [InlineData("2026-07-01", 2027, 2027)]  // next season added early
    public void FollowsTheSchoolYear_OrASeasonSetUpEarly(string today, int seasonEnds, int expected) =>
        ClassYearCalculator.TeamYear(new Season { EndDate = new DateTime(seasonEnds, 6, 30) }, DateTime.Parse(today)).Should().Be(expected);

    [Fact]
    public void WithoutASeason_ItIsTheSchoolYear() => ClassYearCalculator.TeamYear(null, new DateTime(2026, 12, 23)).Should().Be(2027);
}
