using System.Buffers.Binary;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels.Athletes;
using CloverleafTrack.ViewModels.Leaderboard;
using CloverleafTrack.ViewModels.Meets;
using CloverleafTrack.ViewModels.Seasons;
using CloverleafTrack.Web.ShareCards;
using FluentAssertions;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Tests.Unit.ShareCards;

public class ShareCardTests
{
    public ShareCardTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private static PersonalRecordViewModel Pr(string name, byte? percentile, int marks = 100, int? rank = null, bool relay = false,
        Environment env = Environment.Outdoor) => new()
    {
        EventName = name, Performance = $"{name} mark", Percentile = percentile, EventMarkCount = marks, AllTimeRank = rank,
        IsSchoolRecord = rank == 1, RelayAthletes = relay ? "A B|~|C D" : null, Environment = env
    };

    private static AthleteDetailsViewModel Athlete(int schoolRecords, params PersonalRecordViewModel[] prs) => new()
    {
        FirstName = "Sam", LastName = "Stride", GraduationYear = 2026, TotalSchoolRecords = schoolRecords, PersonalRecords = prs.ToList()
    };

    public static TheoryData<ShareCard> RenderedCards => new()
    {
        ShareCardFactory.ForSection("home")!,
        new ShareCard("Meet", "Short"),
        new ShareCard("Meet", string.Join(" ", Enumerable.Repeat("Invitational", 20)), "x"),
        new ShareCard("Athlete", "Short", "x", "x", "9.99", string.Join(" ", Enumerable.Repeat("Label", 40)), Achievement: true),
        // Longest plausible text everywhere, plus an unbreakable word: must clamp, never spill onto a second page.
        new ShareCard(new string('K', 80), string.Join(" ", Enumerable.Repeat("Invitational", 20)), string.Join(" ", Enumerable.Repeat("Stadium", 40)),
            string.Join(" ", Enumerable.Repeat("Label", 40)), new string('9', 60), string.Join(" / ", Enumerable.Repeat("Bartholomew Featherstonehaugh", 8))),
        new ShareCard("Athlete", "Wolfeschlegelsteinha", "x", "x", "152' 3.25\"", "x"),
        new ShareCard("Athlete", new string('W', 200), "x", "x", "x", "x")
    };

    [Theory]
    [MemberData(nameof(RenderedCards))]
    public void Renders_exactly_one_1200x630_png_well_under_300_kb(ShareCard card)
    {
        var png = card.RenderPages().Should().ContainSingle().Subject;

        png.Take(8).Should().Equal(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)).Should().Be(1200);
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)).Should().Be(630);
        png.Length.Should().BeLessThan(300_000);
    }

    [Fact]
    public void Athlete_leads_with_the_best_individual_event_whatever_its_category()
    {
        var card = ShareCardFactory.ForAthlete(Athlete(0, Pr("100M", 40), Pr("4x400", 99, relay: true), Pr("Discus", 92, rank: 4)));

        card.Title.Should().Be("Sam Stride");
        card.Subtitle.Should().Be("Class of 2026");
        card.StatLabel.Should().Be("Discus");
        card.StatNote.Should().Be("#4 all-time");
        card.Achievement.Should().BeTrue();
    }

    [Fact]
    public void Athlete_ignores_the_percentile_of_events_with_few_marks()
    {
        ShareCardFactory.ForAthlete(Athlete(0, Pr("Rare Event", 100, marks: 1), Pr("800M", 70, env: Environment.Indoor)))
            .StatLabel.Should().Be("800M (indoor)");
    }

    [Theory]
    [InlineData(1, "School record")]
    [InlineData(3, "One of 3 school records held")]
    public void Athlete_leading_with_a_school_record_says_how_many_they_hold(int total, string expected)
    {
        ShareCardFactory.ForAthlete(Athlete(total, Pr("Discus", 100, rank: 1))).StatNote.Should().Be(expected);
    }

    [Fact]
    public void Athlete_prefers_the_school_record_when_percentiles_tie()
    {
        ShareCardFactory.ForAthlete(Athlete(1, Pr("Discus", 100, rank: 2), Pr("Shot Put", 100, rank: 1))).StatLabel.Should().Be("Shot Put");
    }

    [Fact]
    public void Athlete_with_only_relays_or_nothing_still_gets_a_card()
    {
        ShareCardFactory.ForAthlete(Athlete(0, Pr("4x100", 80, relay: true))).StatLabel.Should().Be("4x100");
        ShareCardFactory.ForAthlete(Athlete(0)).Stat.Should().BeNull();
    }

    [Theory]
    [InlineData("2025-05-01", "Personal records", "12")]
    [InlineData("2015-05-01", "Results", "80")] // PR counts before 2020-21 are inflated
    public void Meet_leads_with_prs_only_when_they_are_reliable(string date, string label, string stat)
    {
        var card = ShareCardFactory.ForMeet(new MeetDetailsViewModel
        {
            Name = "Invite", Date = DateTime.Parse(date), LocationName = "Stadium", TotalPerformances = 80, TotalPRs = 12, TotalSchoolRecords = 1, UniqueAthletes = 40
        });

        card.StatLabel.Should().Be(label);
        card.Stat.Should().Be(stat);
        card.StatNote.Should().Be("1 school record  ·  40 athletes");
        card.Achievement.Should().BeFalse("the green pill is for records and ranks only");
    }

    [Fact]
    public void Upcoming_meet_shows_name_date_and_location_only()
    {
        var card = ShareCardFactory.ForMeet(new MeetDetailsViewModel { Name = "Invite", Date = new DateTime(2027, 4, 3), LocationName = "" });

        card.Subtitle.Should().Be("April 3, 2027");
        card.Stat.Should().BeNull();
    }

    [Fact]
    public void Event_shows_the_current_record_with_relay_members_joined()
    {
        var card = ShareCardFactory.ForEvent(new EventPageViewModel
        {
            EventName = "4x100", Gender = Gender.Female, Environment = Environment.Outdoor,
            Record = new() { Holders = ["A B", "C D"], Mark = "49.10", Year = 2024 }
        });

        card.Subtitle.Should().Be("Girls  ·  Outdoor");
        card.StatLabel.Should().Be("School record  ·  2024");
        card.Stat.Should().Be("49.10");
        card.StatNote.Should().Be("A\u00a0B / C\u00a0D");
    }

    [Fact]
    public void Season_with_partial_data_shows_marks_instead_of_prs()
    {
        var season = new SeasonWrapViewModel { Name = "2015-2016", Meets = 1, AthletesCompeted = 20, Results = 1234, PRs = 99, SchoolRecordsSet = 2 };

        ShareCardFactory.ForSeason(season).Stat.Should().Be("99");
        ShareCardFactory.ForSeason(season).Title.Should().Be("2015–16 season");
        season.IsPartialData = true;
        var partial = ShareCardFactory.ForSeason(season);
        partial.StatLabel.Should().Be("Marks recorded");
        partial.Stat.Should().Be("1,234");
        partial.Subtitle.Should().Be("1 meet  ·  20 athletes");
        partial.StatNote.Should().Be("2 school records set");
    }

    [Fact]
    public void Season_without_results_and_unknown_section()
    {
        ShareCardFactory.ForSeason(new SeasonWrapViewModel { Name = "2026-2027" }).Stat.Should().BeNull();
        ShareCardFactory.ForSection("nope").Should().BeNull();
    }
}
