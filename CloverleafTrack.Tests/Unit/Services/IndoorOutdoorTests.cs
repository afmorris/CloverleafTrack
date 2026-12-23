using CloverleafTrack.Services;
using CloverleafTrack.ViewModels.Meets;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

/// <summary>The Meets page keeps indoor and outdoor meets apart, with the half that is next on top.</summary>
public class IndoorOutdoorTests
{
    private static MeetListItemViewModel Meet(string name, string date, bool indoor, int marks = 0) => new() { Name = name, Slug = name, Date = DateTime.Parse(date), Indoor = indoor, PerformanceCount = marks, LocationCity = "Lodi" };

    private static List<MeetsMonthViewModel> Lists(string today, params MeetListItemViewModel[] meets) => MeetsPageBuilder.Build(new MeetsIndexViewModel
    {
        Seasons = [new SeasonMeetsViewModel { SeasonName = "2026-2027", StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2027, 6, 30), Meets = meets.ToList() }]
    }, DateTime.Parse(today)).Seasons[0].Months;

    [Fact]
    public void BeforeTheSeason_IndoorIsFirst_AndEachHalfIsOneList()
    {
        var lists = Lists("2026-12-23", Meet("A", "2027-01-23", true), Meet("B", "2027-02-06", true), Meet("C", "2027-03-27", false));

        lists.Select(l => (l.Id, l.Group, l.GroupNote, l.HideTitle, l.Jump)).Should().Equal(
            ("next-2026-2027-indoor", "Indoor", "2 meets coming up", true, "Indoor"),
            ("next-2026-2027", "Outdoor", "1 meet coming up", true, "Outdoor"));
    }

    [Fact]
    public void MidwayThroughIndoor_TheHeadingComesOnceAndMonthsFollow()
    {
        var lists = Lists("2027-02-01", Meet("A", "2027-01-23", true, 9), Meet("B", "2027-02-06", true), Meet("C", "2027-03-27", false));

        lists.Select(l => (l.Title, l.Group, l.GroupNote, l.HideTitle)).Should().Equal(
            ("Coming up", "Indoor", "2 meets", false), ("January", null, null, false), ("Coming up", "Outdoor", "1 meet coming up", true));
    }

    [Fact]
    public void AfterIndoor_OutdoorIsFirst_AndAMonthWithBothIsSplit()
    {
        var lists = Lists("2027-07-01", Meet("A", "2027-03-06", true, 9), Meet("B", "2027-03-27", false, 9), Meet("C", "2027-05-01", false, 9));

        lists.Select(l => l.Jump).Should().Equal("May", "March", "March, indoor");
        lists.Select(l => (l.Id, l.Title, l.Group)).Should().Equal(
            ("m2027-05", "May", "Outdoor"), ("m2027-03", "March", null), ("m2027-03-indoor", "March", "Indoor"));
    }

    [Fact]
    public void ASeasonWithoutIndoorMeets_HasNoHeadings() =>
        Lists("2027-07-01", Meet("B", "2027-03-27", false, 9)).Should().OnlyContain(l => l.Group == null);
}
