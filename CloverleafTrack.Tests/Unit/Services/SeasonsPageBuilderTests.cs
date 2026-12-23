using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Meets;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class SeasonsPageBuilderTests
{
    private static readonly DateTime Winter = new(2026, 12, 23);

    private static SeasonMeetsViewModel Season(int year, int prs = 0, int records = 0, int marks = 10, DateTime? meet = null) => new()
    {
        SeasonName = $"{year}-{year + 1}", StartDate = new DateTime(year, 12, 1), EndDate = new DateTime(year + 1, 6, 30), TotalPRs = prs, SchoolRecordEvents = records,
        Meets = [new() { Name = "Some Dual", Slug = "some-dual", Date = meet ?? new DateTime(year + 1, 4, 1), PerformanceCount = marks }]
    };

    private static MeetsIndexViewModel Index(params SeasonMeetsViewModel[] seasons) => new() { Seasons = seasons.ToList() };

    [Fact]
    public void Cards_ShowPersonalRecords_AgainstTheMostOfTheThree()
    {
        var page = SeasonsPageBuilder.Build(Index(Season(2025, 220, 14), Season(2024, 440, 1), Season(2023, 110)), new DateTime(2027, 2, 22), Winter);

        page.Lede.Should().Be("Results going back to 2024. Practice for this season starts February 22.");
        page.Latest.Select(s => (s.Label, s.Number, s.NumberLabel, s.Share, s.SchoolRecords, s.Meets, s.Href)).Should().Equal(
            ("2025–26", "220", "personal records", 50, "14 school records", "1 meet", "/seasons/2025-2026/wrap"),
            ("2024–25", "440", "personal records", 100, "1 school record", "1 meet", "/seasons/2024-2025/wrap"),
            ("2023–24", "110", "personal records", 25, null, "1 meet", "/seasons/2023-2024/wrap"));
    }

    [Fact]
    public void Practice_IsNotMentioned_OncePast() =>
        SeasonsPageBuilder.Build(Index(Season(2025)), new DateTime(2026, 2, 22), Winter).Lede.Should().Be("Results going back to 2026.");

    [Fact]
    public void ASeasonWithOnlyASchedule_LinksToIt()
    {
        var row = SeasonsPageBuilder.Build(Index(Season(2026, marks: 0, meet: new DateTime(2027, 4, 1))), null, Winter).Latest.Single();
        (row.Meets, row.Href, row.Number).Should().Be(("1 meet scheduled", "/meets#2026-2027", null));
    }

    [Fact]
    public void OlderSeasons_CountMarks_AndSitBehindTheButton()
    {
        var page = SeasonsPageBuilder.Build(Index(Enumerable.Range(0, 13).Select(i => Season(2016 - i, 999)).ToArray()), null, Winter);

        (page.Latest[0].Number, page.Latest[0].NumberLabel).Should().Be(("10", "marks"));
        (page.Latest.Count, page.Earlier.Count, page.Rest.Count).Should().Be((3, 8, 2));
    }

    [Fact]
    public void Nothing_IsFine() => SeasonsPageBuilder.Build(Index(), null, Winter).Lede.Should().Be("No results on file yet.");
}
