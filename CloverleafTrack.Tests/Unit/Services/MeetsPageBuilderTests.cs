using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Meets;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class MeetsPageBuilderTests
{
    private static readonly DateTime Today = new(2026, 12, 23);

    private static MeetListItemViewModel Meet(string name, DateTime date, int marks = 10, int prs = 0, int records = 0, TeamResultViewModel? result = null, string city = "Lodi") => new()
    {
        Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-'), Date = date, LocationName = "Cloverleaf High School", LocationCity = city,
        PerformanceCount = marks, PRCount = prs, SchoolRecordCount = records, TeamResult = result
    };

    private static MeetsPageViewModel Page(string season, params MeetListItemViewModel[] meets)
    {
        var start = int.Parse(season[..4]);
        return MeetsPageBuilder.Build(new MeetsIndexViewModel
        {
            Seasons = [new SeasonMeetsViewModel { SeasonName = season, StartDate = new DateTime(start, 12, 1), EndDate = new DateTime(start + 1, 6, 30), TotalPRs = 440, SchoolRecordEvents = 14, Meets = meets.OrderBy(m => m.Date).ToList() }]
        }, Today);
    }

    private static TeamResultViewModel Results(params TeamResultEntryViewModel[] entries) => new() { Entries = entries.ToList() };
    private static TeamResultEntryViewModel Dual(Gender gender, string? opponent, decimal us, decimal them) => new() { Gender = gender, OpponentName = opponent, OurScore = us, OpponentScore = them, IsDualStyle = true };
    private static TeamResultEntryViewModel Finish(Gender gender, int place, int? of) => new() { Gender = gender, Place = place, FieldSize = of };

    /// <summary>The team result as the list shows it, for a meet without a known place.</summary>
    private static string? ResultLine(TeamResultViewModel? result)
    {
        var meet = Meet("2026 Meet", new DateTime(2026, 5, 5), result: result, city: "Unknown");
        meet.LocationName = "Unknown Location";
        return Page("2025-2026", meet).Seasons[0].Months[0].Meets[0].Detail;
    }

    [Fact]
    public void AfterTheSeason_TheLedeCountsIt_AndSaysTheNextScheduleIsMissing()
    {
        Page("2025-2026", Meet("2025 Rust Buster", new DateTime(2025, 12, 13)), Meet("2026 OHSAA Division III State Track and Field Championships", new DateTime(2026, 6, 6)))
            .Lede.Should().Be("2 last season, from December to State. The 2026–27 schedule isn’t posted yet.");
    }

    [Fact]
    public void WithUpcomingMeets_TheLedeNamesTheNextOne_AndTheyComeFirstInOrder()
    {
        var page = Page("2026-2027", Meet("2026 Rust Buster", new DateTime(2026, 12, 12)), Meet("2027 Second", new DateTime(2027, 1, 16), 0), Meet("2027 First", new DateTime(2027, 1, 9), 0));

        page.Lede.Should().Be("1 down, 2 to go. Next is First on January 9.");
        page.Seasons[0].Months.Select(m => m.Title).Should().Equal("Coming up", "December");
        page.Seasons[0].Months[0].Meets.Select(m => (m.Name, m.Detail)).Should().Equal(("First", "Saturday, January 9. Lodi"), ("Second", "Saturday, January 16. Lodi"));
    }

    [Fact]
    public void TodaysMeet_IsUpcomingUntilItHasResults()
    {
        Page("2026-2027", Meet("2026 Today", Today, 0)).Lede.Should().Be("1 meet this season. The first is Today today.");
        Page("2026-2027", Meet("2026 Today", Today, 5)).Seasons[0].Months.Single().Title.Should().Be("December");
    }

    [Fact]
    public void Months_AreNewestFirst_AcrossTheNewYear()
    {
        var page = Page("2025-2026", Meet("A", new DateTime(2025, 12, 13)), Meet("B", new DateTime(2026, 5, 2)), Meet("C", new DateTime(2026, 5, 30)), Meet("D", new DateTime(2026, 1, 9)));

        page.Seasons[0].Months.Select(m => (m.Id, m.Title)).Should().Equal(("m2026-05", "May"), ("m2026-01", "January"), ("m2025-12", "December"));
        page.Seasons[0].Months[0].Meets.Select(m => m.Day).Should().Equal("30", "2");
    }

    [Fact]
    public void UnknownMeets_ShowNoDate_AndPrCountsAreLeftOutOfOlderSeasons()
    {
        var season = Page("1985-1986", Meet("1986 Unknown Meet", new DateTime(1986, 5, 1), prs: 9, records: 1, city: "Unknown")).Seasons.Single();

        season.PersonalRecords.Should().BeNull();
        season.SchoolRecords.Should().Be("14 school records");
        season.Months.Single().Title.Should().Be("Date not on file");
        var row = season.Months.Single().Meets.Single();
        (row.Name, row.Day, row.Detail, row.PersonalRecords, row.SchoolRecords).Should().Be(("Meet not on file", null, null, null, "1 school record"));
    }

    [Fact]
    public void Row_HasThePlaceTheResultAndTheCounts()
    {
        var row = Page("2025-2026", Meet("2026 New London Dual", new DateTime(2026, 5, 5), prs: 53, records: 1, result: Results(Dual(Gender.Male, "New London", 84, 48), Dual(Gender.Female, "New London", 102, 30))))
            .Seasons[0].Months[0].Meets[0];

        (row.Name, row.Detail, row.SchoolRecords, row.PersonalRecords).Should().Be(("New London Dual", "Lodi. Boys won 84–48, girls won 102–30", "1 school record", "53 PRs"));
    }

    [Fact]
    public void TeamResult_NamesTheSchools_WhenThereIsMoreThanOne()
    {
        ResultLine(Results(
                Dual(Gender.Male, "Norton", 62, 66), Dual(Gender.Male, "Springfield", 106, 22),
                Dual(Gender.Female, "Norton", 93, 35), Dual(Gender.Female, "Springfield", 108.5m, 20)))
            .Should().Be("Boys lost to Norton 62–66 and beat Springfield 106–22. Girls beat Norton 93–35 and Springfield 108.5–20");
    }

    [Fact]
    public void TeamResult_ReadsPlacesAndTies_AndSkipsRowsWithNeither()
    {
        ResultLine(Results(Finish(Gender.Male, 1, 8), Finish(Gender.Female, 12, null))).Should().Be("Boys 1st of 8, girls 12th");
        ResultLine(Results(Dual(Gender.Female, null, 65, 65))).Should().Be("Girls tied 65–65");
        ResultLine(Results(new TeamResultEntryViewModel { Gender = Gender.Male })).Should().BeNull();
        ResultLine(null).Should().BeNull();
    }

    [Theory]
    [InlineData("2026 OHSAA Division III State Track and Field Championships", "State Championships")]
    [InlineData("2019 OHSAA Seated Division State Track and Field Championships", "State Championships, seated division")]
    [InlineData("2021 Division I District Track Meet\t", "Division I District")]
    [InlineData("2026 Metro Athletic Conference Championships", "Metro Conference Championships")]
    [InlineData("2026 Ohio State High School Qualifier #4", "Ohio State High School Qualifier #4")]
    [InlineData("2026 District Track Meet Day 1", "District, day 1")]
    [InlineData("2026 OHSAA State Track and Field Championships Day 1", "State Championships, day 1")]
    [InlineData("2026 Cloverleaf Youth Track Meet", "Cloverleaf Youth Track Meet")]
    public void ShortMeetLabel_DropsWhatTheListAlreadySays(string name, string expected) => Page("2025-2026", Meet(name, new DateTime(2026, 5, 5))).Seasons[0].Months[0].Meets[0].Name.Should().Be(expected);

    [Fact]
    public void NoMeets_StillHasALede() => MeetsPageBuilder.Build(new MeetsIndexViewModel(), Today).Lede.Should().Be("No meets on file yet.");
}
