using System.Text;
using CloverleafTrack.Models;
using CloverleafTrack.Services;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class MeetCalendarBuilderTests
{
    private static readonly DateTime Created = new(2027, 2, 1, 8, 5, 9, DateTimeKind.Utc);

    private static Meet Meet(int id, string name, DateTime date, Location? location = null) =>
        new() { Id = id, Name = name, Date = date, Location = location ?? new Location { Name = "Bay High School", City = "Bay Village", State = "OH" } };

    private static string Build(params Meet[] meets) => MeetCalendarBuilder.Build(meets, Created, m => $"https://example.com{m.ResultsUrl}.html");

    [Fact]
    public void Upcoming_KeepsTodayAndLater_SoonestFirst()
    {
        var today = new DateTime(2027, 4, 17, 15, 0, 0);
        var result = MeetCalendarBuilder.Upcoming(
            [Meet(1, "Later", new DateTime(2027, 5, 1)), Meet(2, "Past", new DateTime(2027, 4, 16)), Meet(3, "Today", new DateTime(2027, 4, 17))], today);

        result.Select(m => m.Name).Should().Equal("Today", "Later");
    }

    [Fact]
    public void Build_MeetIsAnAllDayEvent_EndingTheNextDay()
    {
        var file = Build(Meet(7, "2027 Bay Rocket Invitational", new DateTime(2027, 4, 30)));

        file.Should().StartWith("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n").And.EndWith("END:VCALENDAR\r\n");
        file.Should().Contain("UID:meet-7@cloverleaftrack.com\r\n")
            .And.Contain("DTSTAMP:20270201T080509Z\r\n")
            .And.Contain("DTSTART;VALUE=DATE:20270430\r\nDTEND;VALUE=DATE:20270501\r\n")
            .And.Contain("SUMMARY:Track: Bay Rocket Invitational\r\n")
            .And.Contain("LOCATION:Bay High School\\, Bay Village\\, OH\r\n");
    }

    [Fact]
    public void Build_NeverAsksToRefresh_BecauseItIsASnapshot() =>
        Build(Meet(1, "A", new DateTime(2027, 4, 1))).Should().NotContain("REFRESH-INTERVAL").And.NotContain("X-PUBLISHED-TTL");

    [Fact]
    public void Build_FoldsLongLinesAt75Bytes_AndLosesNothing()
    {
        var name = "Très long championship; relays, throws & jumps — " + new string('é', 60);
        var file = Build(Meet(1, name, new DateTime(2027, 4, 1)));

        file.Split("\r\n").Should().OnlyContain(line => Encoding.UTF8.GetByteCount(line) <= 75);
        file.Replace("\r\n ", "").Should().Contain("SUMMARY:Track: " + name.Replace(";", "\\;").Replace(",", "\\,") + "\r\n");
    }

    [Fact]
    public void Build_MissingCityAndState_LeavesNoStrayCommas() =>
        Build(Meet(1, "A", new DateTime(2027, 4, 1), new Location { Name = "Home" })).Should().Contain("LOCATION:Home\r\n");

    [Fact]
    public void APlaceNotKnownYet_IsLeftOut() =>
        Build(Meet(1, "A", new DateTime(2027, 4, 1), new Location { Name = "Unknown Location", City = "Unknown", State = "OH" })).Should().NotContain("LOCATION");
}
